(() => {
  "use strict";

  const STORAGE_KEYS = {
    API: "gudu_deepseek_config_v1",
    PROFILES: "gudu_profiles_store_v2",
    LEGACY_ARCHIVE: "gudu_unity_archive_v1",
    LEGACY_HISTORY: "gudu_assessment_history_v1",
    LEGACY_PRESCRIPTION: "gudu_farm_prescription_v1",
  };

  const EMOTION_META = {
    calm: { badge: "🌤️ 平静陪伴", caption: "温和陪伴中 · 随时准备倾听" },
    happy: { badge: "☀️ 开心欣喜", caption: "好开心呀！正在为你今天的收获欢呼～" },
    listening: { badge: "👂 专注倾听", caption: "竖起小耳朵，认真听你讲每一句话..." },
    comfort: { badge: "💛 轻声安慰", caption: "没关系哦，我会一直在身边陪着你慢慢来" },
    encourage: { badge: "🌟 加油鼓励", caption: "你已经迈出很棒的一步啦，继续加油！" },
  };

  const DIALOGUE_MODES = {
    auto: {
      label: "🤖 自动跟随情绪",
      shortTag: "自动情绪",
      desc: "自动模式：阿狸会根据孩子说的话自动判断情绪表情与回应方式；点选右侧任意模式可锁定专属对话风格。",
      prompt: "根据孩子当下话语的情绪自然选择合适的陪伴方式（开心、平静、倾听、安慰或鼓励）。",
    },
    calm: {
      label: "🌤️ 平静陪伴模式",
      shortTag: "平静模式",
      desc: "已锁定「平静陪伴」：语气温和舒缓、节奏放慢，像温暖的老朋友静静陪着孩子聊天。",
      prompt: "【当前锁定：平静陪伴模式】请保持舒缓、平和、不疾不徐的语调，用温和松弛的短句像老朋友一样安静陪伴。",
    },
    happy: {
      label: "☀️ 开心分享模式",
      shortTag: "开心模式",
      desc: "已锁定「开心分享」：放大孩子的正向体验和成就感，多夸赞有趣细节、分享快乐。",
      prompt: "【当前锁定：开心分享模式】请用轻快愉悦的语气，积极放大孩子的小成就与快乐瞬间，多肯定有趣细节（若孩子表达负面情绪也先温柔接住再带向温暖小事）。",
    },
    listening: {
      label: "👂 专注倾听模式",
      shortTag: "倾听模式",
      desc: "已锁定「专注倾听」：少讲道理和建议，先复述确认孩子的感受，再用 1 个温和的小问题引导继续表达。",
      prompt: "【当前锁定：专注倾听模式】不要急着给建议或讲道理！先用简短的话复述并确认孩子的感受，再提出 1 个温和、好回答的开放式小问题引导孩子多说一点。",
    },
    comfort: {
      label: "💛 轻声安慰模式",
      shortTag: "安慰模式",
      desc: "已锁定「轻声安慰」：全程以接纳情绪、轻柔安抚、深呼吸放松和无条件陪伴为主，绝不催促。",
      prompt: "【当前锁定：轻声安慰模式】请完全接纳孩子的任何情绪，给予温暖的口头抱抱与安抚，可轻柔建议一起深呼吸放松，绝不催促或评判。",
    },
    encourage: {
      label: "🌟 加油鼓励模式",
      shortTag: "鼓励模式",
      desc: "已锁定「加油鼓励」：侧重正向肯定、看见微小进步，并把困难拆成 1 个极容易做到的小步骤给孩子打气。",
      prompt: "【当前锁定：加油鼓励模式】请大力肯定孩子哪怕微小的尝试与进步，给予满满信心；如果孩子觉得某件事难，帮他拆成 1 个非常轻松的小步骤。",
    },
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
    sort_produce: "果蔬颜色分类",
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
      {
        session_id: "sess_demo_20261219", user_uid: "xiaoao_001", task_code: "sort_produce",
        task_name: "果蔬颜色分类", status: "completed", help_count: 0, interaction_count: 8,
        mistake_count: 1, self_correction_count: 1, duration_sec: 18.3, completed_at: "2026-12-19 14:19:58",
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
      summary: "农场 7 项任务流畅度明显提升，愿意向阿狸分享看到花开的喜悦。",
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
    profilesStore: null,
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

  function safeSetStorage(key, value) {
    try {
      localStorage.setItem(key, value);
    } catch (_) {}
  }

  function createDefaultPrescription(uid, nickname, age, companionName) {
    return {
      schema_version: "1.0",
      generated_by: "gudu_web_caregiver_studio",
      updated_at: nowShort(),
      child_profile: {
        user_uid: uid,
        nickname,
        age,
        companion_name: companionName,
      },
      farm_settings: {
        target_apple_count: 3,
        enabled_tasks: [
          "greet_ali",
          "sow_flower_field",
          "water_bloom_field",
          "pick_apples",
          "deliver_basket",
          "spin_windmill", "sort_produce",
        ],
        total_enabled_count: 7,
      },
      ai_guidance: {
        style: "gentle_step",
        style_label: AI_STYLE_MAP.gentle_step.label,
        speech_pace: "normal",
        hint_mode: "on_demand",
        caregiver_note: `${nickname}对花田开花和大风车很感兴趣，遇到困难时请鼓励他按 V 键向${companionName}求助，每次只引导一个小步骤。`,
        prompt_addon: "",
      },
    };
  }

  function createProfileRecord({ uid, nickname, age = 7, companion_name = "阿狸", withBaseline = false }) {
    const cleanUid = (uid || "").trim() || `user_${Date.now().toString(36)}`;
    const cleanName = (nickname || "").trim() || "新朋友";
    const cleanAge = Math.max(3, Math.min(99, Number(age) || 7));
    const cleanComp = (companion_name || "").trim() || "阿狸";
    return {
      uid: cleanUid,
      nickname: cleanName,
      age: cleanAge,
      companion_name: cleanComp,
      created_at: nowShort(),
      archive: null,
      archiveSourceLabel: "",
      chatMessages: [],
      assessmentHistory: withBaseline ? JSON.parse(JSON.stringify(DEFAULT_TREND_BASELINE)) : [],
      latestAssessment: null,
      prescription: createDefaultPrescription(cleanUid, cleanName, cleanAge, cleanComp),
      chatMode: "auto",
    };
  }

  function loadProfilesStore() {
    try {
      const raw = localStorage.getItem(STORAGE_KEYS.PROFILES);
      if (raw) {
        const parsed = JSON.parse(raw);
        if (parsed && parsed.profiles && Object.keys(parsed.profiles).length > 0) {
          if (!parsed.profiles[parsed.activeProfileId]) {
            parsed.activeProfileId = Object.keys(parsed.profiles)[0];
          }
          return parsed;
        }
      }
    } catch (_) {}

    // 首次升级迁移旧单人存储到默认档案 xiaoao_001
    const defaultProfile = createProfileRecord({
      uid: "xiaoao_001",
      nickname: "小奥",
      age: 7,
      companion_name: "阿狸",
      withBaseline: true,
    });

    try {
      const legacyArchive = JSON.parse(localStorage.getItem(STORAGE_KEYS.LEGACY_ARCHIVE) || "null");
      if (legacyArchive && legacyArchive.archive) {
        defaultProfile.archive = legacyArchive.archive;
        defaultProfile.archiveSourceLabel = legacyArchive.label || "已导入档案";
      }
      const legacyHistory = JSON.parse(localStorage.getItem(STORAGE_KEYS.LEGACY_HISTORY) || "null");
      if (Array.isArray(legacyHistory)) {
        defaultProfile.assessmentHistory = legacyHistory;
      }
      const legacyRx = JSON.parse(localStorage.getItem(STORAGE_KEYS.LEGACY_PRESCRIPTION) || "null");
      if (legacyRx && legacyRx.farm_settings) {
        defaultProfile.prescription = legacyRx;
      }
    } catch (_) {}

    const store = {
      activeProfileId: defaultProfile.uid,
      profiles: { [defaultProfile.uid]: defaultProfile },
    };
    safeSetStorage(STORAGE_KEYS.PROFILES, JSON.stringify(store));
    return store;
  }

  function saveProfilesStore() {
    if (!state.profilesStore) return;
    safeSetStorage(STORAGE_KEYS.PROFILES, JSON.stringify(state.profilesStore));
  }

  function getActiveProfile() {
    const store = state.profilesStore;
    if (!store || !store.profiles) return null;
    return store.profiles[store.activeProfileId] || Object.values(store.profiles)[0];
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

  // ==================== Ali Avatar & Dialogue Mode Engine ====================
  function setAliEmotion(emotion) {
    const key = EMOTION_META[emotion] ? emotion : "calm";
    const stage = $("ali-stage");
    stage.dataset.emotion = key;
    $("ali-state-badge").textContent = EMOTION_META[key].badge;
    $("ali-mood-caption").textContent = EMOTION_META[key].caption;
  }

  function setDialogueMode(mode, notify = true) {
    const key = DIALOGUE_MODES[mode] ? mode : "auto";
    const profile = getActiveProfile();
    if (profile) {
      if (notify) writeProfile(profile, "", "PUT", { chat_mode: key });
      profile.chatMode = key;
      saveProfilesStore();
    }

    $("ali-mode-indicator").textContent = DIALOGUE_MODES[key].label;
    $("ali-mode-desc").textContent = DIALOGUE_MODES[key].desc;

    document.querySelectorAll(".emotion-pill").forEach((pill) => {
      pill.classList.toggle("active", pill.dataset.mode === key);
    });

    if (key !== "auto") {
      setAliEmotion(key);
    } else {
      setAliEmotion("calm");
    }

    if (notify) {
      showToast(`已切换为：${DIALOGUE_MODES[key].label}`);
    }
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
        setDialogueMode(pill.dataset.mode, true);
      });
    });
  }

  // ==================== Multi-Profile Management ====================
  function renderProfileSwitcher() {
    const select = $("profile-switcher");
    const store = state.profilesStore;
    const profiles = Object.values(store.profiles);

    select.innerHTML = profiles
      .map(
        (p) =>
          `<option value="${escapeHtml(p.uid)}" ${p.uid === store.activeProfileId ? "selected" : ""}>${escapeHtml(
            p.nickname
          )}（${p.age}岁 · ${escapeHtml(p.uid)}）</option>`
      )
      .join("");
  }

  function renderProfileModalList() {
    const listEl = $("profile-modal-list");
    const store = state.profilesStore;
    const profiles = Object.values(store.profiles);

    listEl.innerHTML = profiles
      .map((p) => {
        const active = p.uid === store.activeProfileId;
        const hasArc = Boolean(p.archive);
        const evalCnt = (p.assessmentHistory || []).length;
        const chatCnt = (p.chatMessages || []).length;
        return `
          <div class="profile-card-row ${active ? "active" : ""}">
            <div class="profile-card-info">
              <strong>${escapeHtml(p.nickname)}（${p.age}岁 · 伙伴：${escapeHtml(p.companion_name)}）${
          active ? " · 当前使用中" : ""
        }</strong>
              <span>编号：${escapeHtml(p.uid)} ｜ ${hasArc ? "已导入 Unity 档案" : "暂无 Unity 档案"} ｜ 评估 ${evalCnt} 次 ｜ 对话 ${chatCnt} 条</span>
            </div>
            <div class="profile-card-actions">
              ${
                active
                  ? `<span class="tag tag-green">使用中</span>`
                  : `<button type="button" class="btn btn-primary btn-sm" data-switch-uid="${escapeHtml(p.uid)}">切换使用</button>`
              }
              ${
                profiles.length > 1
                  ? `<button type="button" class="btn btn-ghost btn-sm" data-delete-uid="${escapeHtml(p.uid)}">删除</button>`
                  : ""
              }
            </div>
          </div>
        `;
      })
      .join("");

    listEl.querySelectorAll("[data-switch-uid]").forEach((btn) => {
      btn.addEventListener("click", () => {
        switchActiveProfile(btn.dataset.switchUid);
        $("profile-modal").classList.add("hidden");
      });
    });

    listEl.querySelectorAll("[data-delete-uid]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const uid = btn.dataset.deleteUid;
        const target = store.profiles[uid];
        if (!target) return;
        if (!window.confirm(`确定删除「${target.nickname} (${uid})」的${online ? "共享数据库" : "本地"}档案及所有关联记录吗？此操作无法撤销。`)) {
          return;
        }
        if (blocked()) return;
        if (online) return enqueue("/profiles/" + encodeURIComponent(uid), "DELETE", null, r => {
          requested = r.active_user_uid;
          $("profile-modal").classList.add("hidden");
        });
        delete store.profiles[uid];
        if (store.activeProfileId === uid) {
          store.activeProfileId = Object.keys(store.profiles)[0];
        }
        saveProfilesStore();
        syncUIForActiveProfile();
        renderProfileModalList();
        showToast(`已删除档案「${target.nickname}」`);
      });
    });
  }

  function switchActiveProfile(uid) {
    const store = state.profilesStore;
    if (!store.profiles[uid]) return;
    if (blocked()) return renderProfileSwitcher();
    if (online) {
      if (dirty && !confirm("切换档案将放弃未下发的处方，继续吗？")) return renderProfileSwitcher();
      return activate(uid);
    }
    dirty = false;
    store.activeProfileId = uid;
    saveProfilesStore();
    syncUIForActiveProfile();
    showToast(`已切换至「${store.profiles[uid].nickname}」的专属档案（数据完全独立）`);
  }

  function initProfileManager() {
    $("profile-switcher").addEventListener("change", (e) => {
      switchActiveProfile(e.target.value);
    });

    const modal = $("profile-modal");
    $("btn-open-profiles").addEventListener("click", () => {
      renderProfileModalList();
      modal.classList.remove("hidden");
    });
    $("btn-close-profiles").addEventListener("click", () => modal.classList.add("hidden"));
    modal.addEventListener("click", (e) => {
      if (e.target === modal) modal.classList.add("hidden");
    });

    $("new-profile-form").addEventListener("submit", (e) => {
      e.preventDefault();
      const name = $("new-profile-name").value.trim();
      if (!name) return;
      const age = Number($("new-profile-age").value) || 7;
      const companion = $("new-profile-companion").value.trim() || "阿狸";
      let uid = $("new-profile-uid").value.trim().replace(/[^a-zA-Z0-9_-]/g, "_");
      if (!uid) {
        uid = `user_${Date.now().toString(36)}`;
      }
      if (state.profilesStore.profiles[uid]) {
        showToast(`档案编号「${uid}」已存在，请换一个编号或留空自动生成`);
        return;
      }

      const rec = createProfileRecord({
        uid,
        nickname: name,
        age,
        companion_name: companion,
        withBaseline: false, // 新建个人档案默认干净空白，绝不混入别人数据
      });
      if (blocked()) return;
      dirty = false;
      if (online) return enqueue("/profiles", "POST", {
        user_uid: uid, nickname: name, age, companion_name: companion, set_active: true
      }, () => { requested = uid; modal.classList.add("hidden"); });
      state.profilesStore.profiles[uid] = rec;
      state.profilesStore.activeProfileId = uid;
      saveProfilesStore();

      $("new-profile-name").value = "";
      $("new-profile-uid").value = "";
      modal.classList.add("hidden");
      syncUIForActiveProfile();
      showToast(`已为「${name}」创建全新独立档案并切换使用！`);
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

  // Keep the full archive for storage and sync. Only the view is filtered.
  let farmView = { mode: "current", sessions: [], archive: null, label: "", comparison: "" };

  function trainingSessions(archive) {
    const groups = new Map();
    function add(row, field, time) {
      let id = String(row.session_id || "").trim();
      // Older bundled demos used a separate id for the seventh task.
      if (id === "sess_demo" && row.task_code === "sort_produce" && time === "2026-12-19 14:19:58")
        id = "sess_demo_20261219";
      if (!groups.has(id)) {
        const stamp = /^sess_(\d{4})(\d{2})(\d{2})_(\d{2})(\d{2})(\d{2})/.exec(id);
        const start = stamp ? stamp.slice(1,4).join("-") + " " + stamp.slice(4).join(":") : "";
        groups.set(id, {id, start, first:"", rehab_tasks:[], dialogue_logs:[]});
      }
      const group = groups.get(id);
      group[field].push(row);
      if (time && (!group.first || time < group.first)) group.first = time;
    }
    for (const t of archive?.rehab_tasks || []) add(t, "rehab_tasks", t.completed_at);
    for (const d of archive?.dialogue_logs || []) add(d, "dialogue_logs", d.created_at);
    return [...groups.values()].map(g => ({
      ...g, date:g.start ? g.start + "." + (g.id.split("_")[3] || "0") : g.first,
      title:g.id ? g.start || g.first || g.id : "未分场旧记录"
    })).sort((a,b) => Number(!!b.id) - Number(!!a.id) || b.date.localeCompare(a.date) || b.id.localeCompare(a.id));
  }

  function compareTraining(target, sessions) {
    if (!target?.id || !target.date) return "缺少明确场次或时间，暂不比较。";
    const history = sessions.filter(g => g.id && g.date && g.date < target.date);
    if (!history.length) return "暂无更早的训练记录，暂不判断变化。";
    const codes = [...new Set(target.rehab_tasks.map(t => t.task_code).filter(Boolean))];
    const pairs = [];
    const matched = new Set();
    const mean = (rows, key) => rows.reduce((n,t) => n + (Number(t[key]) || 0), 0) / rows.length;
    for (const code of codes) {
      const current = target.rehab_tasks.filter(t => t.task_code === code);
      const past = history.flatMap(g => {
        const rows = g.rehab_tasks.filter(t => t.task_code === code);
        if (rows.length) matched.add(g.id);
        return rows;
      });
      if (past.length) pairs.push({current, past});
    }
    const intro = "以 " + target.title + " 为观察场次，";
    if (!pairs.length) return intro + "与此前 " + history.length + " 场没有相同任务，暂不判断变化。";
    // Give each common task type equal weight, even if repeated many times.
    function metric(key, unit) {
      const avg = side => (pairs.reduce((n,p) => n + mean(p[side], key), 0) / pairs.length).toFixed(1);
      const current = avg("current"), past = avg("past");
      const delta = Number((current - past).toFixed(1));
      const change = delta === 0 ? "持平" : (delta > 0 ? "多 " : "少 ") + Math.abs(delta) + unit;
      return current + unit + "（历史 " + past + unit + "，" + change + "）";
    }
    let result = intro + "与此前 " + matched.size + " 场共有 " + pairs.length +
      " 类任务。按任务类型等权计算，平均耗时 " + metric("duration_sec", " 秒") +
      "，平均求助 " + metric("help_count", " 次") + "。";
    const sorting = pairs.find(p => p.current[0].task_code === "sort_produce");
    if (sorting) {
      for (const [field, name] of [["mistake_count","分错"],["self_correction_count","自我纠正"]]) {
        result += "果蔬分类平均" + name + " " + mean(sorting.current,field).toFixed(1) +
          " 次（历史 " + mean(sorting.past,field).toFixed(1) + " 次）。";
      }
    }
    return result;
  }

  function prepareFarmView() {
    const profile = getActiveProfile();
    const full = profile?.archive;
    const sessions = trainingSessions(full);
    const mode = $("training-mode");
    const picker = $("training-session");
    const same = profile?.uid === farmView.uid && full === farmView.full;
    if (!same && (profile?.uid !== farmView.uid || profile?.archiveSourceLabel !== farmView.source))
      mode.value = "current";
    const prior = picker.value;
    mode.querySelector('[value="history"]').disabled = sessions.length < 2;
    if (mode.value === "history" && sessions.length < 2) mode.value = "current";
    picker.replaceChildren(...sessions.slice(1).map((g,i) =>
      new Option(g.title + " · " + g.rehab_tasks.length + " 条任务", String(i+1))));
    const index = sessions.findIndex(g => g.id === farmView.selected);
    if (index > 0 && farmView.mode === "history") picker.value = same ? prior : String(index);
    picker.hidden = mode.value !== "history";
    const selected = sessions[mode.value === "history" ? Number(picker.value) : 0];
    const all = mode.value === "all";
    const label = all ? "全部累计" : (mode.value === "history" ? "历史训练" : "本次训练") +
      (selected ? " · " + selected.title : "");
    const archive = !selected ? null : all ? full :
      {...full, rehab_tasks:selected.rehab_tasks, dialogue_logs:selected.dialogue_logs};
    farmView = {uid:profile?.uid, sessions, full, source:profile?.archiveSourceLabel, selected:selected?.id,
      mode:mode.value, label, archive, comparison:compareTraining(selected,sessions)};
    $("training-summary").textContent = selected ? label + " · " + archive.rehab_tasks.length +
      " 条任务 · " + archive.dialogue_logs.length + " 条对话" : "等待第一条农场记录";
    $("training-details").hidden = !selected;
    $("training-comparison").textContent = farmView.comparison;
    $("training-details").querySelector("summary").textContent = all ? "最新一场与历史对比" : "与更早训练对比";
    $("btn-run-assessment").textContent = assessmentButtonText();
  }

  function assessmentButtonText() {
    return farmView.archive ? "✨ 生成评估 · " + $("training-mode").selectedOptions[0].textContent
      : "✨ 生成本次综合心理评估";
  }

  function changeTraining() {
    prepareFarmView();
    renderArchiveStatusStrip();
    renderFarmMemoryCard();
    renderCaregiverDashboard();
  }

  function summarizeArchive(archive) {
    if (!archive) return null;
    const tasks = archive.rehab_tasks || [];
    const logs = archive.dialogue_logs || [];
    const uniqueTaskCodes = new Set(tasks.map((t) => t.task_code || t.task_name));
    const sessionCount = archive === farmView.archive && farmView.mode === "all" ? farmView.sessions.length : 1;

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
      totalMistakes: tasks.reduce((n,t) => n + Number(t.mistake_count || 0), 0),
      totalSelfCorrections: tasks.reduce((n,t) => n + Number(t.self_correction_count || 0), 0),
      totalTaskRecords: tasks.length,
      sessionCount,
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

  function applyUnityArchive(rawArchive, sourceLabel, isDemoPreset = false) {
    const normalized = normalizeArchive(rawArchive);
    let profile = getActiveProfile();

    // 防串档检测：导入真实 Unity 档案时，如 user_uid 与当前个人档案不一致，提示切换或新建
    if (!isDemoPreset && normalized.user?.user_uid && profile && normalized.user.user_uid !== profile.uid) {
      const impUid = normalized.user.user_uid;
      const impName = normalized.user.nickname || impUid;
      const existing = state.profilesStore.profiles[impUid];
      if (existing) {
        if (
          window.confirm(
            `检测到该 Unity 档案属于「${existing.nickname} (${impUid})」。\n点击「确定」自动切换到 TA 的专属档案并导入（避免与「${profile.nickname}」的数据混用）；\n点击「取消」则导入到当前档案「${profile.nickname}」中。`
          )
        ) {
          state.profilesStore.activeProfileId = impUid;
          profile = existing;
        }
      } else {
        if (
          window.confirm(
            `检测到新的儿童档案「${impName} (${impUid})」。\n点击「确定」为 TA 自动创建独立专属档案并切换过去（数据完全隔离）；\n点击「取消」则导入到当前档案「${profile.nickname}」中。`
          )
        ) {
          const created = createProfileRecord({
            uid: impUid,
            nickname: impName,
            age: normalized.user.age || 7,
            companion_name: normalized.user.companion_name || "阿狸",
            withBaseline: false,
          });
          state.profilesStore.profiles[impUid] = created;
          state.profilesStore.activeProfileId = impUid;
          profile = created;
        }
      }
    }

    $("training-mode").value = "current";
    profile.archive = normalized;
    profile.archiveSourceLabel = sourceLabel || "rehab_archive.json";
    saveProfilesStore();

    syncUIForActiveProfile();
    showToast(`已将 Unity 档案导入至「${profile.nickname}」的专属空间（${profile.archiveSourceLabel}）`);
  }

  function renderArchiveStatusStrip() {
    const badge = $("archive-status-badge");
    const textEl = $("archive-status-text");
    const profile = getActiveProfile();
    const archive = farmView.archive;
    if (!archive) {
      badge.classList.remove("loaded");
      textEl.textContent = `当前档案「${profile?.nickname || "小奥"}」尚未导入 Unity 农场档案（点击右上角导入或加载演示，仅归属本人）`;
      return;
    }
    const s = summarizeArchive(archive);
    badge.classList.add("loaded");
    textEl.textContent = `「${profile.nickname}」已联动 ${profile.archiveSourceLabel} · 达成 ${Math.min(s.uniqueTaskCount, 7)} 项任务，耗时 ${s.totalDuration}s，求助 ${s.totalHelp} 次`;
  }

  function renderFarmMemoryCard() {
    const body = $("farm-memory-body");
    const tag = $("memory-sync-tag");
    const profile = getActiveProfile();
    const archive = farmView.archive;
    if (!archive) {
      tag.textContent = "等待档案";
      tag.className = "tag tag-amber";
      body.innerHTML = `<p class="muted-note">「${escapeHtml(
        profile?.nickname || "当前用户"
      )}」尚未导入 Unity 农场记录。点击右上角「导入 Unity 档案」选择 <code>database/rehab_archive.json</code>，或点「加载演示档案」体验联动（仅保存到当前个人档案）。</p>`;
      return;
    }

    const s = summarizeArchive(archive);
    tag.textContent = $("training-mode").selectedOptions[0].textContent;
    tag.className = "tag tag-green";

    const tagsHtml = s.taskShortNames
      .slice(0, 8)
      .map((name) => `<span class="memory-task-tag">✓ ${escapeHtml(name)}</span>`)
      .join("");

    body.innerHTML = `
      <div class="memory-stats">
        <span class="memory-stat-chip">👧 专属档案：<strong>${escapeHtml(profile.nickname)}</strong></span>
        <span class="memory-stat-chip">⏱️ 总耗时：<strong>${s.totalDuration}s</strong></span>
        <span class="memory-stat-chip">🙋 求助：<strong>${s.totalHelp} 次</strong></span>
        <span class="memory-stat-chip">💬 农场对话：<strong>${s.dialogueCount} 条</strong></span>
      </div>
      <div class="memory-task-tags">${tagsHtml || '<span class="muted-note">暂无任务明细</span>'}</div>
    `;
  }

  function renderCaregiverDashboard() {
    const dropMeta = $("dropzone-meta");
    const profile = getActiveProfile();
    const archive = farmView.archive;
    if (!archive) {
      dropMeta.textContent = `当前正在查看「${profile?.nickname || "个人"}」的独立看板，尚未导入 Unity 档案`;
      $("kpi-completed").textContent = "0 / 7";
      $("kpi-sessions").textContent = "训练场次：0 次";
      $("kpi-duration").textContent = "0.0 s";
      $("kpi-avg-duration").textContent = "单任务平均：--";
      $("kpi-help").textContent = "0 次";
      $("kpi-help-note").textContent = "求助是积极的社交信号";
      $("kpi-dialogues").textContent = "0 条";
      $("kpi-interactions").textContent = "场景道具交互：0 次";
      $("task-count-tag").textContent = "0 条记录";
      $("dialogue-count-tag").textContent = "0 条对话";
      $("unity-task-list").innerHTML = `<p class="muted-note">「${escapeHtml(
        profile?.nickname || "当前用户"
      )}」暂无 Unity 任务记录，可导入本人的 <code>rehab_archive.json</code>。</p>`;
      $("unity-dialogue-timeline").innerHTML = `<p class="muted-note">导入档案后，这里将回放「${escapeHtml(
        profile?.nickname || "当前用户"
      )}」在农场里的真实语音/文字互动。</p>`;
      renderTaskBarChart([]);
      return;
    }

    const s = summarizeArchive(archive);
    dropMeta.textContent = `当前已加载（归属 ${profile.nickname}）：${profile.archiveSourceLabel}（更新 ${archive.user.updated_at} · Schema v${archive.schema_version}）`;

    $("kpi-completed").textContent = `${Math.min(s.uniqueTaskCount, 7)} / 7`;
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
    if (!archive.rehab_tasks.length) {
      taskListEl.innerHTML = `<p class="muted-note">档案中暂无任务完成记录。</p>`;
    } else {
      taskListEl.innerHTML = archive.rehab_tasks
        .map((t) => {
          const dur = (Number(t.duration_sec) || 0).toFixed(1);
          const help = Number(t.help_count) || 0;
          const inter = Number(t.interaction_count) || 0;
          return `
            <div class="task-item">
              <div class="task-item-top">
                ${t.task_code === "sort_produce" || t.mistake_count || t.self_correction_count
                  ? `<span class="tag tag-green">🎯 纠错：分错 ${Number(t.mistake_count || 0)} 次 / 自我纠正 ${Number(t.self_correction_count || 0)} 次</span>` : ""}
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
    if (!archive.dialogue_logs.length) {
      timelineEl.innerHTML = `<p class="muted-note">档案中暂无 Unity 语音/文字对话流水。</p>`;
    } else {
      timelineEl.innerHTML = archive.dialogue_logs
        .map((d) => {
          const isChild = d.speaker !== archive.user.companion_name;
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
    archive.rehab_tasks.forEach((t) => {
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
        if (online) return enqueue("/archive/import", "POST", normalizeArchive(parsed), r => activate(r.user_uid));
        applyUnityArchive(parsed, file.name, false);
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
        const profile = getActiveProfile();
        const demoCopy = JSON.parse(JSON.stringify(DEMO_UNITY_ARCHIVE));
        if (profile) {
          demoCopy.user.user_uid = profile.uid;
          demoCopy.user.nickname = profile.nickname;
          demoCopy.user.companion_name = profile.companion_name;
          demoCopy.user.age = profile.age;
          demoCopy.rehab_tasks.forEach((t) => {
            t.user_uid = profile.uid;
            if (t.task_name) t.task_name = t.task_name.replace(/阿狸/g, profile.companion_name);
          });
          demoCopy.dialogue_logs.forEach((d) => {
            d.user_uid = profile.uid;
            d.speaker = d.speaker === "阿狸" ? profile.companion_name : profile.nickname;
            d.content = d.content.replace(/小奥/g, profile.nickname).replace(/阿狸/g, profile.companion_name);
            d.task_context = d.task_context.replace(/阿狸/g, profile.companion_name);
          });
        }
        applyUnityArchive(demoCopy, "阳光农场演示样例档案", true);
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

  // ==================== Chat System (Empathy + Mode Switching + Unity Memory) ====================
  function renderMessageBubble(item, profile) {
    const container = $("chat-messages");
    const row = document.createElement("div");
    row.className = `msg-row ${item.role}`;
    const speaker = item.role === "ali" ? (profile?.companion_name || "阿狸") : (profile?.nickname || "小奥");
    row.innerHTML = `
      <div class="msg-meta">
        <strong>${escapeHtml(speaker)}</strong>
        <span>${escapeHtml(item.time || "")}</span>
        ${item.tag ? `<span class="tag tag-amber">${escapeHtml(item.tag)}</span>` : ""}
      </div>
      <div class="msg-bubble">${escapeHtml(item.content)}</div>
    `;
    container.appendChild(row);
    container.scrollTop = container.scrollHeight;
  }

  function appendChatMessage(role, content, extraTag = "") {
    const profile = getActiveProfile();
    if (!profile) return;
    const item = {
      role, // 'ali' | 'child'
      content,
      time: nowTimeOnly(),
      tag: extraTag,
    };
    if (online) enqueue("/dialogues", "POST", {
      ...item, user_uid: profile.uid, speaker: role === "ali" ? profile.companion_name : profile.nickname,
      source: "web", input_mode: "text", created_at: nowShort() + ":" + String(new Date().getSeconds()).padStart(2,"0"),
      client_event_id: "web_" + crypto.randomUUID()
    });
    profile.chatMessages.push(item);
    if (profile.chatMessages.length > 60) {
      profile.chatMessages = profile.chatMessages.slice(-60);
    }
    saveProfilesStore();
    renderMessageBubble(item, profile);
  }

  function renderChatHistory() {
    const profile = getActiveProfile();
    const container = $("chat-messages");
    container.innerHTML = "";
    if (!profile) return;
    if (!profile.chatMessages || profile.chatMessages.length === 0) {
      profile.chatMessages = [];
      if (online) {
        renderMessageBubble({role:"ali", time:nowTimeOnly(), content:`你好呀${profile.nickname}！我是${profile.companion_name}，今天想聊些什么？`}, profile);
        return;
      }
      appendChatMessage(
        "ali",
        `你好呀${profile.nickname}！我是你的专属小伙伴${profile.companion_name}～在阳光农场玩完以后，有什么开心的小事、或者觉得有点难的地方，都可以告诉我哦。`,
        hasRealApiKey() ? "DeepSeek" : "演示陪伴"
      );
      return;
    }
    profile.chatMessages.forEach((m) => renderMessageBubble(m, profile));
  }

  function initWelcomeChat() {
    const profile = getActiveProfile();
    if (!profile) return;
    writeProfile(profile, "/web-chat", "DELETE");
    profile.chatMessages = [];
    saveProfilesStore();
    renderChatHistory();
  }

  function startFarmMemoryGreeting() {
    const profile = getActiveProfile();
    if (!profile) return;

    const s = summarizeArchive(farmView.archive);
    if (!s) return showToast("当前范围还没有农场记录");
    const taskPreview = s.taskShortNames.slice(0, 3).join("、");
    const slowestText = s.slowestTask
      ? `我记得你在「${TASK_LABELS[s.slowestTask.task_code] || s.slowestTask.task_name}」那里花了 ${Number(s.slowestTask.duration_sec).toFixed(0)} 秒，真的很认真没有放弃！`
      : "";
    const greeting = `${profile.nickname}！我记得我们在阳光农场里的经历哦～${taskPreview ? "你完成了" + taskPreview + "！" : ""}${slowestText}玩完之后，现在心里感觉怎么样呀？`;

    if (profile.chatMode === "auto") setAliEmotion("happy");
    appendChatMessage("ali", greeting, "农场记忆联动");
    triggerAliSpeaking(greeting);
  }

  function buildFarmContextPrompt() {
    const profile = getActiveProfile();
    if (!profile || !farmView.archive) {
      return `儿童昵称：${profile?.nickname || "小奥"}（${profile?.age || 7}岁），伙伴：${profile?.companion_name || "阿狸"}。当前尚未导入 Unity 农场训练档案。`;
    }
    const s = summarizeArchive(farmView.archive);
    const taskLines = farmView.archive.rehab_tasks.slice(-30)
      .map((t) => `- ${t.task_name || t.task_code}：耗时 ${Number(t.duration_sec).toFixed(1)}s，求助 ${t.help_count} 次，交互 ${t.interaction_count} 次`)
      .join("\n");
    const recentLogs = farmView.archive.dialogue_logs
      .slice(-6)
      .map((d) => `- ${d.speaker}(${d.input_mode})：${d.content}`)
      .join("\n");
    return `儿童昵称：${profile.nickname}（${profile.age}岁），伙伴：${profile.companion_name}。
训练范围：${farmView.label}。
Unity 3D 阳光农场行为表现摘要：完成 ${s.uniqueTaskCount} 类任务，累计耗时 ${s.totalDuration} 秒，主动按 V 求助 ${s.totalHelp} 次，交互 ${s.totalInteractions} 次，分错 ${s.totalMistakes} 次，自我纠正 ${s.totalSelfCorrections} 次。
任务明细（最多30条）：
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

  const demoReplyCounters = {
    negative: 0,
    difficult: 0,
    positive: 0,
    neutral: 0,
    calm: 0,
    happy: 0,
    listening: 0,
    comfort: 0,
    encourage: 0,
  };

  function pickRotating(bucket, list) {
    const idx = (demoReplyCounters[bucket] || 0) % list.length;
    demoReplyCounters[bucket] = idx + 1;
    return list[idx];
  }

  function generateDemoReply(userText, chatMode = "auto") {
    const text = userText.toLowerCase();
    const profile = getActiveProfile();
    const name = profile?.nickname || "小奥";
    const comp = profile?.companion_name || "阿狸";
    const s = summarizeArchive(farmView.archive);
    const shortQuote = userText.length > 16 ? `${userText.slice(0, 16)}…` : userText;

    // 若用户锁定了专属对话模式，严格按该模式风格回复
    if (chatMode === "comfort") {
      return {
        emotion: "comfort",
        reply: pickRotating("comfort", [
          `抱抱你呀${name}，听到你说「${shortQuote}」，${comp}想先轻轻拍拍你。不管现在心里什么感觉都没关系，我们一起慢吸一口气、再慢慢呼出来，我一直在这里陪着你。`,
          `谢谢你把心里话告诉${comp}，${name}真的很勇敢。今天不用着急做任何事，觉得累或不舒服就先靠在${comp}旁边休息一会儿，好吗？`,
          `${comp}懂你的感受哦，${name}。难受的时候不需要勉强笑出来，只要你想聊，我随时都在这里安静陪着你。`,
        ]),
      };
    }

    if (chatMode === "listening") {
      return {
        emotion: "listening",
        reply: pickRotating("listening", [
          `我听到了哦${name}，你刚才提到了「${shortQuote}」。当时心里最明显的感觉是什么样的呀？愿意再多跟我讲一点点吗？`,
          `嗯嗯，${comp}竖起小耳朵在认真听呢～关于刚才这件事，最让你在意的是哪一小部分呀？慢慢说，我不催你。`,
          `谢谢你愿意分享「${shortQuote}」给我听！如果给现在的心情选一种天气，你觉得像小太阳、微风还是小云朵呢？`,
        ]),
      };
    }

    if (chatMode === "encourage") {
      return {
        emotion: "encourage",
        reply: pickRotating("encourage", [
          `${name}已经迈出很棒的一步啦！只要愿意开口说出「${shortQuote}」，本身就超值得鼓掌！接下来我们只定一个超轻松的小目标，一步一步来就能做到！`,
          `哇，${comp}特别佩服你愿意去尝试！就算一开始有点慢也没关系，每次试一点点就是进步，我相信${name}一定可以的！`,
          `给你一朵大大的阳光小红花！${s ? `你在农场已经完成 ${Math.min(s.uniqueTaskCount, 7)} 项任务了，` : ""}继续保持这份勇敢，${comp}一直在旁边给你加油！`,
        ]),
      };
    }

    if (chatMode === "happy") {
      return {
        emotion: "happy",
        reply: pickRotating("happy", [
          `哈哈，跟${name}聊天真开心！听到你说「${shortQuote}」，${comp}的尾巴都忍不住摇起来啦～今天还有什么好玩的小瞬间想分享吗？`,
          `太棒啦${name}！把开心的事和${comp}分享，快乐就会变成双倍哦！待会儿我们还可以去看看阳光农场的大风车和满园鲜花呢～`,
          `耶！${comp}为你欢呼！希望今天这份暖暖的好心情能一直陪着${name}！`,
        ]),
      };
    }

    if (chatMode === "calm") {
      return {
        emotion: "calm",
        reply: pickRotating("calm", [
          `嗯嗯，${comp}安安静静听着呢，${name}。就像阳光慢慢照在农场草坪上一样，我们不急不躁，想到什么就聊什么。`,
          `收到啦${name}～和你这样平平静静地聊会儿天，感觉真舒服。现在身体和呼吸都放松一点了吗？`,
          `慢慢来就好，${name}。无论今天发生什么，${comp}都会像温和的小太阳一样稳稳陪在你身边。`,
        ]),
      };
    }

    // auto 模式：先识别否定与负向情绪，再识别困难求助，最后正向与常规
    const hasNegatedPositive = /不开心|不高兴|不喜欢|不好玩|不好看|不快乐|没意思|没劲|不舒服|不想/.test(text);
    const hasNegativeMood = /难过|伤心|委屈|生气|讨厌|哭|低落|郁闷|孤单|无聊|紧张|害怕|怕|累|焦虑|烦/.test(text);

    if (hasNegatedPositive || hasNegativeMood) {
      return {
        emotion: "comfort",
        reply: pickRotating("negative", [
          `抱抱你呀${name}，听起来你现在心里有点不开心呢。没关系的，难过或者不想笑的时候不用勉强自己，${comp}会安安静静陪在你旁边。愿意告诉我发生什么事了吗？`,
          `谢谢你愿意把不开心的心情告诉${comp}，这已经非常勇敢啦！我们可以先一起深吸一口气，慢慢吐出来～想不想聊一聊是什么让你觉得不舒服呀？`,
          `${comp}听到了哦，${name}现在心情有点低落对不对？不管什么原因，你的感受都很重要。今天不需要着急完成任务，我陪你慢慢休息一会儿好不好？`,
        ]),
      };
    }

    if (/难|着急|不会|求助|苹果|卡|找不到|慢|失败/.test(text)) {
      const helpHint = s && s.totalHelp > 0 ? `在这些农场记录里你主动向我求助了 ${s.totalHelp} 次，说明你很懂得找帮手呢！` : "";
      return {
        emotion: "encourage",
        reply: pickRotating("difficult", [
          `觉得有点难是很正常的呀！${helpHint}遇到着急的时候，可以先停下来喘口气，再叫${comp}一起拆成一小步一小步来哦。`,
          `没关系呀${name}，慢慢来一点都不丢人～就像在阳光农场里一样，卡住了随时问${comp}，我们一起想办法！`,
        ]),
      };
    }

    if (/花|浇水|种子|开心|高兴|喜欢|风车|棒|好玩|漂亮|好看|谢谢/.test(text)) {
      return {
        emotion: "happy",
        reply: pickRotating("positive", [
          `哇，听到你这么说我也好开心呀！看到满园鲜花哗啦啦盛开、祈愿大风车转起来的时候，${name}一定很有成就感吧～`,
          `太棒啦${name}！你今天笑起来的样子一定特别可爱，农场里还有哪一个小角落是你最想再逛一次的呀？`,
          `${comp}给你鼓掌！把开心的事分享给好朋友，快乐就会变成双倍哦～`,
        ]),
      };
    }

    const neutralReplies = s
      ? [
          `我认真听到你说的啦${name}！在这些农场记录中，你完成了 ${Math.min(s.uniqueTaskCount, 7)} 项任务，真的很棒。现在还想跟${comp}多聊两句，还是点击下方生成专属心理评估雷达图呢？`,
          `嗯嗯，${comp}一直在认真听呢～你可以随便说说今天心里的小想法，不管开心还是有点小烦恼都可以告诉我哦。`,
        ]
      : [
          `${comp}认真听到啦，谢谢你愿意跟我说话～（提示：当前为演示模式，点击右上角「配置 Key」导入你的 secrets.json 就能让${comp}接入真实 DeepSeek 自由对话哦！）`,
          `嗯嗯，我都在听着呢${name}！你今天的心情更像温暖的小太阳，还是有点小云朵呀？`,
        ];
    return {
      emotion: "calm",
      reply: pickRotating("neutral", neutralReplies),
    };
  }

  async function sendChatMessage(rawText) {
    const text = (rawText || "").trim();
    const profile = getActiveProfile();
    if (!text || state.isBusy || !profile) return;

    state.isBusy = true;
    $("btn-send-chat").disabled = true;
    appendChatMessage("child", text);

    const activeMode = profile.chatMode || "auto";
    const modeMeta = DIALOGUE_MODES[activeMode] || DIALOGUE_MODES.auto;
    if (activeMode === "auto") {
      setAliEmotion("listening");
    }

    try {
      let replyText = "";
      let emotion = activeMode === "auto" ? "calm" : activeMode;

      if (hasRealApiKey()) {
        const caregiverNote = $("rx-caregiver-note")?.value?.trim() || "";
        const systemPrompt = `你是孤独症儿童康复平台中的温暖虚拟小伙伴「${profile.companion_name}」，正在陪伴「${profile.nickname}」（${profile.age}岁）进行日常心理倾诉。
对话模式指令：
${modeMeta.prompt}
要求：
1. 语气真诚、温柔、简短（2～3 句话，85字以内），适合儿童理解，多肯定和共情，严禁说教或临床诊断口吻。
2. 结合以下 Unity 3D 阳光农场行为记忆自然回应（如有）：
${buildFarmContextPrompt()}
${caregiverNote ? `3. 家长/康复师特别备注：${caregiverNote}` : ""}
4. 请在回复最开头用方括号标注你此刻的表情情绪，只能从 [calm]、[happy]、[listening]、[comfort]、[encourage] 中选一个，例如：[happy] ${profile.nickname}真棒！`;

        const historyMsgs = profile.chatMessages.slice(-8).map((m) => ({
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
          if (activeMode === "auto") emotion = match[1].toLowerCase();
          replyText = rawReply.slice(match[0].length).trim();
        } else {
          replyText = rawReply;
        }
        const bubbleTag = activeMode === "auto" ? "DeepSeek 实时" : `${modeMeta.shortTag} · DeepSeek`;
        appendChatMessage("ali", replyText, bubbleTag);
      } else {
        await new Promise((r) => setTimeout(r, 380));
        const demo = generateDemoReply(text, activeMode);
        emotion = activeMode === "auto" ? demo.emotion : activeMode;
        replyText = demo.reply;
        const bubbleTag = activeMode === "auto" ? "演示模式" : `${modeMeta.shortTag} · 演示`;
        appendChatMessage("ali", replyText, bubbleTag);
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
        const profile = getActiveProfile();
        const comp = profile?.companion_name || "阿狸";
        sendChatMessage((chip.dataset.prompt || "").replace(/阿狸/g, comp));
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
  function assessmentMessages(profile) {
    // Web messages have no Unity session id. Do not attribute later chats to a past session.
    return farmView.mode === "history" ? [] : profile?.chatMessages || [];
  }

  function computeDemoAssessment() {
    const profile = getActiveProfile();
    const s = summarizeArchive(farmView.archive);
    const childMsgs = assessmentMessages(profile).filter((m) => m.role === "child").map((m) => m.content).join(" ");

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
      ? `结合 Unity 农场完成的 ${Math.min(s.uniqueTaskCount, 7)} 项任务（总耗时 ${s.totalDuration}s、求助 ${s.totalHelp} 次），`
      : "结合本次网页陪伴对话表现，";

    const slowestAdvice = s?.slowestTask
      ? `在农场「${TASK_LABELS[s.slowestTask.task_code] || s.slowestTask.task_name}」环节用时相对较长（${Number(s.slowestTask.duration_sec).toFixed(1)}s），下轮可在「任务处方」中适当降低目标数量或选用「超温柔分步拆解」语气。`
      : "建议结合 Unity 农场训练档案进行双端联合评估，以获取更具体的生活技能任务观察参考。";

    const nick = profile?.nickname || "小奥";
    const comp = profile?.companion_name || "阿狸";
    return {
      mood_label,
      emotion_state,
      scores,
      keywords: keywords.slice(0, 5),
      summary: `${archiveDesc}${nick}整体处于「${mood_label}」状态。面对伙伴${comp}具备良好的互动安全感（${scores.safety}分）与沟通意愿（${scores.social}分），能够通过简短语言或求助行为表达当下需求。`,
      child_suggestion: hasTension
        ? `觉得紧张、不开心或有点累的时候，告诉${comp}是非常厉害的做法哦！我们慢慢呼吸，下一轮农场先玩你最喜欢的花田和大风车吧！`
        : `${nick}今天表现太棒啦！你一步一步完成了农场小任务，还愿意把心情告诉${comp}，送你一朵大大的阳光小红花！`,
      caregiver_advice: `${slowestAdvice} 日常可延续“先肯定情绪、再拆解单一步骤”的互动节奏，强化孩子主动求助后的正向反馈。`,
      source_badge: s ? `已融合 Unity ${Math.min(s.uniqueTaskCount, 7)} 项行为记录（演示分析）` : "纯对话评估（演示分析）",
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
    if (state.isBusy) return;
    state.isBusy = true;
    const btn = $("btn-run-assessment");
    $("training-mode").disabled = $("training-session").disabled = true;
    btn.disabled = true;
    btn.textContent = "⏳ 正在融合双端数据进行分析...";

    try {
      let result = null;
      const profile = getActiveProfile();
      const s = summarizeArchive(farmView.archive);

      if (hasRealApiKey()) {
        const transcript = assessmentMessages(profile)
          .map((m) => `${m.role === "ali" ? profile.companion_name : profile.nickname}：${m.content}`)
          .join("\n");

        const prompt = `请作为孤独症儿童康复与心理陪伴辅助评估专家，综合分析以下【Unity 3D 农场行为数据】与【Web 情感陪伴对话】，严格只输出一个 JSON 对象（不要任何多余解释文字）：

【Unity 农场行为档案】
${buildFarmContextPrompt()}

【同一儿童的训练对比】
${farmView.comparison}
在 summary 中用具体数据描述所选场次与此前相同任务的变化，并在 caregiver_advice 中提供一条观察建议。全部累计模式仅以最新场次对比此前场次。缺少可比记录时明确说明，不推断进步或退步。求助、速度与纠错次数不能单独作为能力或情绪结论，注意任务难度、任务数量和未完成训练的影响。网页对话是独立背景，不能归入某一农场场次。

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
          source_badge: s ? `DeepSeek 融合 Unity ${Math.min(s.uniqueTaskCount, 7)} 项行为` : "DeepSeek 对话评估",
        };
      } else {
        await new Promise((r) => setTimeout(r, 450));
        result = computeDemoAssessment();
      }

      if (s) {
        result.source_badge = farmView.label + " · " + result.source_badge;
        result.summary += " " + (farmView.mode === "all" ? "最新一场对比：" : "") + farmView.comparison;
      }
      const timestamp = nowShort();
      profile.latestAssessment = { ...result, created_at: timestamp };
      renderAssessmentCard(profile.latestAssessment);
      if (profile.chatMode === "auto") {
        setAliEmotion(result.emotion_state);
      }

      // Push into this user's own Trend History (加分项 5)
      const seqNum = profile.assessmentHistory.length + 1;
      profile.assessmentHistory.push({
        ...result,
        id: `eval_${Date.now()}`,
        label: `第 ${seqNum} 次 · ${s ? farmView.label + " · " : ""}${result.mood_label.split("·")[0].trim()}`,
        created_at: timestamp,
        mood_label: result.mood_label,
        is_demo: !hasRealApiKey(),
        scores: { ...result.scores },
        summary: result.summary,
      });
      writeProfile(profile, "/assessments", "POST", profile.assessmentHistory.at(-1));
      saveProfilesStore();
      renderTrendSection();

      showToast(`已为「${profile.nickname}」生成专属心理评估，并记入个人趋势图！`);
    } catch (err) {
      showToast(`评估生成失败：${err.message}`);
    } finally {
      state.isBusy = false;
      $("training-mode").disabled = $("training-session").disabled = false;
      btn.disabled = false;
      btn.textContent = assessmentButtonText();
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
    const profile = getActiveProfile();
    const history = profile?.assessmentHistory || [];
    $("trend-count-tag").textContent = `${profile?.nickname || ""} · ${history.length} 次记录`;

    const listEl = $("assessment-history-list");
    if (!history.length) {
      listEl.innerHTML = `<p class="muted-note">「${escapeHtml(
        profile?.nickname || "当前用户"
      )}」暂无评估历史（数据完全独立）。前往「阿狸心理陪伴与评估室」生成评估即可自动绘制个人趋势曲线。</p>`;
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
          writeProfile(profile, "/assessments/" + encodeURIComponent(id), "DELETE");
          profile.assessmentHistory = profile.assessmentHistory.filter((x) => x.id !== id);
          saveProfilesStore();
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
      const profile = getActiveProfile();
      if (!profile) return;
      profile.assessmentHistory = DEFAULT_TREND_BASELINE.map(x => ({...x, id:profile.uid + "_" + x.id}));
      writeProfile(profile, "/assessments", "POST", {bulk:profile.assessmentHistory, replace:true});
      saveProfilesStore();
      renderTrendSection();
      showToast(`已为「${profile.nickname}」加载 4 期演示基线走势`);
    });

    $("btn-clear-trend").addEventListener("click", () => {
      const profile = getActiveProfile();
      if (!profile) return;
      writeProfile(profile, "/assessments", "DELETE");
      profile.assessmentHistory = [];
      profile.latestAssessment = null;
      saveProfilesStore();
      renderTrendSection();
      showToast(`已清空「${profile.nickname}」的评估趋势历史`);
    });
  }

  // ==================== Caregiver Prescription Studio (加分项 6) ====================
  function buildPrescriptionObject() {
    const profile = getActiveProfile();
    const nickname = $("rx-child-name").value.trim() || profile?.nickname || "小奥";
    const age = Math.max(3, Math.min(99, Number($("rx-child-age").value) || profile?.age || 7));
    const companionName = $("rx-companion-name").value.trim() || profile?.companion_name || "阿狸";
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
        user_uid: profile?.uid || "xiaoao_001",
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

  function updatePrescriptionPreview(persist = false) {
    $("rx-apple-readout").textContent = `${$("rx-apple-count").value} 个`;
    const obj = buildPrescriptionObject();
    $("rx-json-preview").textContent = JSON.stringify(obj, null, 2);
    if (persist) {
      const profile = getActiveProfile();
      if (profile) {
        profile.prescription = obj;
        profile.nickname = obj.child_profile.nickname;
        profile.age = obj.child_profile.age;
        profile.companion_name = obj.child_profile.companion_name;
        saveProfilesStore();
        renderProfileSwitcher();
        renderProfileNameBindings(profile);
      }
    }
    return obj;
  }

  function applyPrescriptionPreset(preset) {
    dirty = true;
    const checkboxes = document.querySelectorAll("#rx-task-checks input[type='checkbox']");
    const sets = {
      full: ["greet_ali", "sow_flower_field", "water_bloom_field", "pick_apples", "deliver_basket", "spin_windmill", "sort_produce"],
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
      $("rx-caregiver-note").value = "本轮采用低压力入门模式，不要求全部完成，重点鼓励孩子和伙伴打招呼、看花开与转风车。";
    } else if (preset === "garden") {
      $("rx-apple-count").value = "2";
      document.querySelector("input[name='rx-ai-style'][value='playful_praise']").checked = true;
      $("rx-caregiver-note").value = "重点训练「种子袋播种 → 水壶浇水 → 36 朵花盛开」的顺序因果体验，多用生动语言夸奖花开瞬间。";
    } else {
      $("rx-apple-count").value = "3";
      document.querySelector("input[name='rx-ai-style'][value='gentle_step']").checked = true;
      $("rx-speech-pace").value = "normal";
      $("rx-caregiver-note").value = "标准 7 项全流程训练，鼓励孩子遇到困难时按 V 键向伙伴求助，每次只引导一个小步骤。";
    }

    updatePrescriptionPreview(true);
    showToast("已切换康复任务处方预设");
  }

  function applyPrescriptionToForm(profile) {
    if (!profile) return;
    const cfg =
      profile.prescription ||
      createDefaultPrescription(profile.uid, profile.nickname, profile.age, profile.companion_name);
    $("rx-child-name").value = cfg.child_profile?.nickname || profile.nickname;
    $("rx-child-age").value = String(cfg.child_profile?.age || profile.age);
    $("rx-companion-name").value = cfg.child_profile?.companion_name || profile.companion_name;
    $("rx-apple-count").value = String(cfg.farm_settings?.target_apple_count || 3);

    const enabled = Array.isArray(cfg.farm_settings?.enabled_tasks)
      ? cfg.farm_settings.enabled_tasks
      : ["greet_ali", "sow_flower_field", "water_bloom_field", "pick_apples", "deliver_basket", "spin_windmill", "sort_produce"];
    document.querySelectorAll("#rx-task-checks input[type='checkbox']").forEach((cb) => {
      cb.checked = enabled.includes(cb.value);
    });

    const style = Object.hasOwn(AI_STYLE_MAP, cfg.ai_guidance?.style) ? cfg.ai_guidance.style : "gentle_step";
    const radio = document.querySelector(`input[name='rx-ai-style'][value='${style}']`);
    if (radio) radio.checked = true;
    $("rx-speech-pace").value = cfg.ai_guidance?.speech_pace || "normal";
    $("rx-hint-mode").value = cfg.ai_guidance?.hint_mode || "on_demand";
    $("rx-caregiver-note").value = cfg.ai_guidance?.caregiver_note || "";
    updatePrescriptionPreview(false);
  }

  function initPrescriptionStudio() {
    const formInputs = document.querySelectorAll(
      "#rx-child-name, #rx-child-age, #rx-companion-name, #rx-apple-count, #rx-speech-pace, #rx-hint-mode, #rx-caregiver-note, #rx-task-checks input, input[name='rx-ai-style']"
    );
    formInputs.forEach((el) => {
      el.addEventListener("input", () => updatePrescriptionPreview(true));
      el.addEventListener("change", () => updatePrescriptionPreview(true));
    });

    document.querySelectorAll("[data-preset]").forEach((btn) => {
      btn.addEventListener("click", () => applyPrescriptionPreset(btn.dataset.preset));
    });

    $("btn-save-rx").addEventListener("click", () => {
      updatePrescriptionPreview(true);
      if (online) {
        const p = getActiveProfile();
        if (!p.prescription.farm_settings.enabled_tasks.length) return showToast("请至少选择一项任务");
        const submitted = p.prescription;
        return writeProfile(p, "/prescription", "PUT", submitted, () => {
          if (getActiveProfile().prescription !== submitted) return;
          dirty = false;
          $("rx-saved-tag").textContent = "已写入 SQLite · Unity 将自动生效";
          showToast("处方已下发，在线农场将在下一次轮询时更新");
        });
      }
      $("rx-saved-tag").textContent = "已保存到个人档案";
      showToast("任务处方草稿已保存到当前个人档案");
    });

    $("btn-copy-rx").addEventListener("click", async () => {
      const text = JSON.stringify(updatePrescriptionPreview(true), null, 2);
      try {
        await navigator.clipboard.writeText(text);
        showToast("已复制 farm_config.json 到剪贴板");
      } catch (_) {
        showToast("复制受限，请直接点击「导出 farm_config.json」下载文件");
      }
    });

    $("btn-export-rx").addEventListener("click", () => {
      const cfg = updatePrescriptionPreview(true);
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

  // ==================== Active Profile Full UI Sync ====================
  function renderProfileNameBindings(profile) {
    if (!profile) return;
    const nick = profile.nickname || "新朋友";
    const comp = profile.companion_name || "阿狸";

    document.title = `${nick}与${comp} · 孤独症儿童智能评估与社会适应康复平台`;
    $("brand-title").textContent = `${nick}与${comp} · 智能评估与康复平台`;
    $("tab-label-child").textContent = `${comp}心理陪伴与评估室`;
    $("ali-card-title").textContent = `小伙伴 · ${comp}`;
    $("memory-card-subtitle").textContent = `${comp}会根据上方选择的训练范围回顾${nick}的表现`;
    $("btn-start-farm-chat").textContent = `💬 让${comp}结合农场经历主动开启对话`;
    $("chat-card-subtitle").textContent = `支持打字或语音，${comp}会温柔倾听并记住农场里的点点滴滴`;
    $("chat-input").placeholder = `和${nick}的小伙伴${comp}说点什么吧...（按 Enter 发送）`;
    $("assess-child-title").textContent = `🌟 给${nick}的暖心鼓励卡`;
    $("kpi-help-label").textContent = `按 V 主动求助${comp}`;
  }

  function syncUIForActiveProfile() {
    const profile = getActiveProfile();
    if (!profile) return;

    renderProfileNameBindings(profile);
    renderProfileSwitcher();
    prepareFarmView();
    renderArchiveStatusStrip();
    renderFarmMemoryCard();
    renderCaregiverDashboard();
    renderChatHistory();
    renderTrendSection();
    if (!dirty && !document.activeElement?.closest(".rx-form")) applyPrescriptionToForm(profile);
    setDialogueMode(profile.chatMode || "auto", false);

    if (profile.latestAssessment) {
      renderAssessmentCard(profile.latestAssessment);
    } else {
      const latest = profile.assessmentHistory[profile.assessmentHistory.length - 1];
      renderAssessmentCard({
        mood_label: latest?.mood_label || "等待首次评估",
        scores: latest?.scores || { joy: 75, calm: 75, social: 75, clarity: 75, safety: 75 },
        keywords: [profile.nickname, "独立个人档案", "等待新评估"],
        summary:
          latest?.summary ||
          `当前为「${profile.nickname}」的专属独立空间。与${profile.companion_name}聊上几句或导入本人的 Unity 农场档案后，点击右上角「生成本次综合心理评估」，系统将为 TA 生成专属五维画像并记入个人趋势图。`,
        child_suggestion: `${profile.nickname}你好呀！${profile.companion_name}会一直温柔陪着你，慢慢表达你的想法就好哦！`,
        caregiver_advice: `当前仅展示「${profile.nickname}」本人的独立评估记录，绝不混用他人数据。`,
        source_badge: latest ? "历史参考画像" : "全新空白档案",
        created_at: latest?.created_at || "--",
      });
    }
  }

  // ==================== Bootstrap ====================
  let online = false, base = "", lastSeq = -1, pending = 0, polling = false, dirty = false;
  let requested = new URLSearchParams(location.search).get("uid");
  let queue = Promise.resolve();
  const blocked = () => state.isBusy || state.isRecording;

  function connectionStatus(value) {
    online = value;
    $("backend-sync-pill").classList.toggle("online", online);
    $("backend-sync-pill").textContent = online ? "🟢 SQLite 自动同步中" : "📦 离线静态模式";
    $("btn-sync-now").classList.toggle("hidden", !online);
    $("btn-save-rx").textContent = online ? "🚀 保存并自动下发给 Unity" : "💾 保存处方草稿";
  }

  async function api(path, method = "GET", body, timeout = 5000) {
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), timeout);
    try {
      const response = await fetch(base + "/api" + path, {
        method, signal:controller.signal, cache:"no-store",
        headers: body ? {"Content-Type":"application/json"} : {},
        body: body ? JSON.stringify(body) : undefined
      });
      const result = await response.json();
      if (!response.ok || !result.ok) throw new Error(result.error || "同步失败");
      return result;
    } finally { clearTimeout(timer); }
  }

  function enqueue(path, method, body, done) {
    pending++;
    queue = queue.then(() => api(path, method, body)).then(result => done?.(result))
      .catch(e => showToast("未同步到数据库：" + e.message))
      .finally(() => {
        lastSeq = -1;
        if (!--pending) refresh();
      });
  }

  function writeProfile(p, suffix, method, body, done) {
    if (online) enqueue("/profiles/" + encodeURIComponent(p.uid) + suffix, method, body, done);
  }

  function activate(uid) {
    enqueue("/profiles/active", "POST", {user_uid:uid}, () => {
      requested = uid;
      dirty = false;
    });
  }

  async function refresh(force = false) {
    if (polling || blocked() || pending) return;
    polling = true;
    try {
      const previous = getActiveProfile();
      if (!online) {
        const fromFile = location.protocol === "file:";
        const health = await api(fromFile ? "/discover" : "/health", "GET", null, 1500);
        if (health.service !== "gudu-rehab-sqlite-backend") return;
        if (fromFile) {
          if (!dirty && !$("chat-input").value.trim())
            location.replace(base + "/" + (requested ? "?uid=" + encodeURIComponent(requested) : ""));
          return;
        }
      } else if (!force) {
        const status = await api("/sync/status?user_uid=" + encodeURIComponent(previous.uid)).catch(() => api("/sync/status"));
        if (status.sync_seq === lastSeq) return;
      }
      const list = await api("/profiles");
      const profiles = Object.create(null);
      for (const info of list.profiles) {
        const uid = info.user_uid;
        const cached = Object.hasOwn(state.profilesStore.profiles, uid) && state.profilesStore.profiles[uid];
        profiles[uid] = {...(cached || createProfileRecord({...info, uid})), ...info, uid, chatMode:info.chat_mode};
      }
      const uid = (requested && profiles[requested]) ? requested : list.active_user_uid;
      const editing = dirty || document.activeElement?.closest(".rx-form");
      if (previous.uid !== uid && !requested && (editing || $("chat-input").value.trim())) return;
      const data = await api("/profiles/" + encodeURIComponent(uid) + "/web-state");
      if (pending || blocked() || data.sync_seq !== list.sync_seq) return;
      if (previous.uid !== uid) {
        if (!requested && (dirty || $("chat-input").value.trim())) return;
        $("chat-input").value = "";
        dirty = false;
        $("rx-saved-tag").textContent = "已实时生成";
      }
      const p = profiles[uid];
      const before = previous.uid === uid && previous.archive;
      const archive = normalizeArchive(data.archive);
      Object.assign(p, {
        archive, archiveSourceLabel:"SQLite", chatMessages:data.web_chat_messages.slice(-60),
        assessmentHistory:data.assessments, latestAssessment:data.assessments.at(-1) || null,
        prescription:previous.uid === uid && dirty ? previous.prescription : data.prescription
      });
      const increased = before && (archive.rehab_tasks.length > before.rehab_tasks.length ||
        archive.dialogue_logs.length > before.dialogue_logs.length);
      state.profilesStore = {profiles, activeProfileId:uid};
      if (location.search && location.protocol !== "file:") {
        const url = new URL(location.href);
        url.searchParams.set("uid", uid);
        history.replaceState(null, "", url);
      }
      requested = null;
      lastSeq = data.sync_seq;
      connectionStatus(true);
      saveProfilesStore();
      syncUIForActiveProfile();
      if (increased) showToast("🔄 已自动同步「" + p.nickname + "」在 Unity 农场的最新记录");
      else if (force) showToast("已同步最新档案");
    } catch (e) {
      connectionStatus(false);
      if (force) showToast("同步失败：" + e.message);
    } finally { polling = false; }
  }

  async function startSync() {
    const input = $("backend-url");
    input.value = localStorage.getItem("guduBackend") || "";
    input.onchange = () => {
      const value = input.value.trim().replace(/\/+$/, "");
      if (value && !/^https?:\/\/(localhost|127\.0\.0\.1)(:\d+)?$/.test(value))
        return showToast("请填写 localhost 或 127.0.0.1 本地地址");
      safeSetStorage("guduBackend", value);
      showToast("已保存服务地址，刷新页面后生效");
    };
    $("btn-sync-now").onclick = () => refresh(true);
    document.querySelector(".rx-form").addEventListener("input", () => {
      dirty = true;
      $("rx-saved-tag").textContent = "草稿待保存";
    });
    if (location.protocol === "https:" && !input.value.startsWith("https://")) return;
    base = location.protocol === "http:" ? "" : input.value || "http://127.0.0.1:8765";
    await refresh();
    if (!online && input.value && input.value !== base) {
      base = input.value;
      await refresh();
    }
    setInterval(() => refresh(), 3000);
  }

  async function init() {
    state.profilesStore = loadProfilesStore();

    $("training-mode").onchange = changeTraining;
    $("training-session").onchange = changeTraining;
    initTabs();
    initProfileManager();
    initEmotionPills();
    initArchiveImportControls();
    initChatControls();
    initTrendControls();
    initPrescriptionStudio();
    initSettingsModal();

    $("btn-run-assessment").addEventListener("click", runPsychologicalAssessment);

    syncUIForActiveProfile();
    await startSync();
  }

  window.addEventListener("DOMContentLoaded", init);
})();

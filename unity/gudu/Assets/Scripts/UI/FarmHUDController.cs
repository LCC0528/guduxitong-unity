using GuduRehab.AI;
using GuduRehab.Core;
using GuduRehab.Data;
using GuduRehab.Farm;
using GuduRehab.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GuduRehab.UI
{
    /// <summary>
    /// 阳光小农场 HUD 控制器（圆角治愈风格）：
    /// 实时更新三项独立任务行、进度条、状态徽章、阿狸圆角对话卡、语音状态条与交互提示胶囊。
    /// </summary>
    public class FarmHUDController : MonoBehaviour
    {
        public PlayerController playerController;
        public FarmTaskManager taskManager;
        public VoiceChatController voiceChatController;

        [Header("Styled Panels (Applied on Awake)")]
        public Image taskCardBg;
        public Image taskHeaderBg;
        public Image farmEmblemImage;
        public Image taskProgressTrack;
        public Image taskProgressFill;
        public Image taskCountBadgeBg;
        public Text taskCountBadgeText;

        [Header("6 Task Rows")]
        public Image[] taskRowBgs = new Image[6];
        public Image[] taskIconImages = new Image[6];
        public Image[] taskBadgeBgs = new Image[6];
        public Text[] taskBadgeTexts = new Text[6];
        public Text[] taskTitleTexts = new Text[6];
        public Text statsText;

        [Header("Top-Right Status Panel")]
        public Image statusCardBg;
        public Image keyStatusDot;
        public Text keyStatusText;
        public Text archiveStatusText;
        public Button reloadKeysButton;
        public Button restartButton;

        [Header("Center Floating Prompt & Toast")]
        public GameObject interactPromptRoot;
        public Image interactPromptBg;
        public Text interactPromptText;
        public GameObject toastRoot;
        public Image toastBg;
        public Text toastText;

        [Header("Bottom Chat Panel")]
        public Image chatCardBg;
        public Image speakerAvatarBg;
        public Text speakerAvatarText;
        public Text dialogueSpeakerText;
        public Text dialogueBodyText;
        public Image voiceIndicatorBg;
        public Text voiceStatusText;
        public InputField fallbackInputField;
        public Image fallbackInputBg;
        public Button sendTextButton;
        public Button quickGreetButton;
        public Button quickWhatToDoButton;
        public Button quickWhereAppleButton;

        [Header("Collapsible Panel Roots & Mini Pills (Auto-wired if null)")]
        public GameObject taskPanelRoot;
        public GameObject statusPanelRoot;
        public GameObject chatPanelRoot;
        public Button taskCollapseButton;
        public Button statusCollapseButton;
        public Button chatCollapseButton;
        public Button taskMiniExpandButton;
        public Text taskMiniExpandText;
        public Button statusMiniExpandButton;
        public Text statusMiniExpandText;
        public Image statusMiniDot;
        public Button chatMiniExpandButton;
        public Text chatMiniExpandText;
        public Image chatMiniAvatar;
        public Button toggleAllHudButton;
        public Text toggleAllHudText;
        public Button bgmToggleButton;
        public Text bgmToggleText;

        private float _toastHideAt;
        private float _toastPopTimer;
        private float _avatarPopTimer;
        private float _targetProgressFill;
        private Sprite _aliAvatarSprite;
        private Sprite _xiaoAoAvatarSprite;

        private bool _taskCollapsed;
        private bool _statusCollapsed;
        private bool _chatCollapsed;
        private float _promptExpandedY = 286f;
        private string _lastShortDialogue = "展开阿狸对话 ▲ · 按住 V 可直接说话";

        private static readonly string[] TaskIconResourceNames =
        {
            "ui_icon_task_greet",
            "ui_icon_task_seed",
            "ui_icon_task_water",
            "ui_icon_task_apple",
            "ui_icon_task_basket",
            "ui_icon_task_windmill"
        };

        // 治愈柔和色板
        private readonly Color _cardIvory = new Color(0.99f, 0.98f, 0.95f, 0.96f);
        private readonly Color _cardBorder = new Color(0.79f, 0.85f, 0.80f, 0.72f);
        private readonly Color _headerSage = new Color(0.90f, 0.96f, 0.92f, 1f);
        private readonly Color _rowPendingBg = new Color(0.98f, 0.96f, 0.91f, 0.94f);
        private readonly Color _rowDoneBg = new Color(0.88f, 0.96f, 0.89f, 0.98f);
        private readonly Color _badgePending = new Color(0.93f, 0.60f, 0.22f, 1f);
        private readonly Color _badgeDone = new Color(0.22f, 0.66f, 0.42f, 1f);
        private readonly Color _textDark = new Color(0.20f, 0.24f, 0.20f, 1f);
        private readonly Color _textDone = new Color(0.16f, 0.48f, 0.30f, 1f);

        private readonly Color _idleVoiceColor = new Color(0.20f, 0.49f, 0.37f, 0.96f);
        private readonly Color _recordingVoiceColor = new Color(0.88f, 0.31f, 0.25f, 0.98f);
        private readonly Color _aliColor = new Color(0.90f, 0.44f, 0.20f, 1f);
        private readonly Color _xiaoAoColor = new Color(0.22f, 0.54f, 0.84f, 1f);

        private void Awake()
        {
            ChineseFontHelper.ApplyToHierarchy(transform);
            _aliAvatarSprite = UIStyleHelper.LoadCustomUISprite("ui_avatar_ali");
            _xiaoAoAvatarSprite = UIStyleHelper.LoadCustomUISprite("ui_avatar_xiaoao");
            ApplyRoundedStyles();
        }

        private void ApplyRoundedStyles()
        {
            UIStyleHelper.ApplyIllustratedCardStyle(taskCardBg, 0.97f, true);
            UIStyleHelper.ApplyHeaderBannerStyle(taskHeaderBg, _headerSage);

            if (farmEmblemImage != null)
            {
                Sprite emblem = UIStyleHelper.LoadCustomUISprite("ui_icon_farm_emblem");
                if (emblem != null)
                {
                    farmEmblemImage.sprite = emblem;
                    farmEmblemImage.type = Image.Type.Simple;
                    farmEmblemImage.preserveAspect = true;
                    farmEmblemImage.color = Color.white;
                }
            }

            UIStyleHelper.ApplyPillStyle(taskProgressTrack, new Color(0.86f, 0.90f, 0.84f, 1f));
            UIStyleHelper.ApplyPillStyle(taskProgressFill, _badgeDone);
            UIStyleHelper.ApplyPillStyle(taskCountBadgeBg, _badgePending);

            for (int i = 0; i < FarmTaskManager.TotalTaskCount; i++)
            {
                if (i < taskRowBgs.Length)
                {
                    UIStyleHelper.ApplyCardStyle(taskRowBgs[i], _rowPendingBg, false, new Color(0.86f, 0.82f, 0.72f, 0.55f));
                }
                if (i < taskBadgeBgs.Length) UIStyleHelper.ApplyPillStyle(taskBadgeBgs[i], _badgePending);

                if (taskIconImages != null && i < taskIconImages.Length && taskIconImages[i] != null && i < TaskIconResourceNames.Length)
                {
                    Sprite iconSp = UIStyleHelper.LoadCustomUISprite(TaskIconResourceNames[i]);
                    if (iconSp != null)
                    {
                        taskIconImages[i].sprite = iconSp;
                        taskIconImages[i].type = Image.Type.Simple;
                        taskIconImages[i].preserveAspect = true;
                        taskIconImages[i].color = Color.white;
                    }
                }
            }

            UIStyleHelper.ApplyIllustratedCardStyle(statusCardBg, 0.97f, true);
            if (keyStatusDot != null)
            {
                keyStatusDot.sprite = UIStyleHelper.GetCircleSprite();
                keyStatusDot.type = Image.Type.Simple;
            }

            StyleButton(reloadKeysButton, new Color(0.27f, 0.57f, 0.78f, 1f));
            StyleButton(restartButton, new Color(0.92f, 0.48f, 0.25f, 1f));

            UIStyleHelper.ApplyPillStyle(interactPromptBg, new Color(0.14f, 0.25f, 0.20f, 0.94f), true);
            UIStyleHelper.ApplyPillStyle(toastBg, new Color(0.19f, 0.58f, 0.38f, 0.97f), true);

            UIStyleHelper.ApplyIllustratedCardStyle(chatCardBg, 0.97f, true);
            ApplySpeakerAvatarVisual(false);

            UIStyleHelper.ApplyPillStyle(voiceIndicatorBg, _idleVoiceColor, false);
            UIStyleHelper.ApplyCardStyle(fallbackInputBg, new Color(0.95f, 0.96f, 0.92f, 1f), false, new Color(0.80f, 0.84f, 0.76f, 0.92f));

            StyleButton(sendTextButton, new Color(0.22f, 0.60f, 0.40f, 1f));
            StyleButton(quickGreetButton, new Color(0.94f, 0.55f, 0.24f, 1f));
            StyleButton(quickWhatToDoButton, new Color(0.23f, 0.59f, 0.46f, 1f));
            StyleButton(quickWhereAppleButton, new Color(0.85f, 0.35f, 0.31f, 1f));
        }

        private void ApplySpeakerAvatarVisual(bool isPlayer)
        {
            if (speakerAvatarBg == null) return;

            Sprite portrait = isPlayer ? _xiaoAoAvatarSprite : _aliAvatarSprite;
            if (portrait != null)
            {
                speakerAvatarBg.sprite = portrait;
                speakerAvatarBg.type = Image.Type.Simple;
                speakerAvatarBg.preserveAspect = true;
                speakerAvatarBg.color = Color.white;
                if (speakerAvatarText != null) speakerAvatarText.gameObject.SetActive(false);
            }
            else
            {
                speakerAvatarBg.sprite = UIStyleHelper.GetCircleSprite();
                speakerAvatarBg.type = Image.Type.Simple;
                speakerAvatarBg.color = isPlayer ? _xiaoAoColor : _aliColor;
                if (speakerAvatarText != null)
                {
                    speakerAvatarText.gameObject.SetActive(true);
                    speakerAvatarText.text = isPlayer ? "小奥" : "阿狸";
                }
            }
        }

        private static void StyleButton(Button btn, Color color)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                UIStyleHelper.ApplyPillStyle(img, color, false);
            }
        }

        private void Start()
        {
            if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
            if (taskManager == null) taskManager = FindAnyObjectByType<FarmTaskManager>();
            if (voiceChatController == null) voiceChatController = FindAnyObjectByType<VoiceChatController>();

            if (playerController != null)
            {
                playerController.OnInteractPromptChanged += HandleInteractPromptChanged;
            }
            if (taskManager != null)
            {
                taskManager.OnTaskStateChanged += RefreshTaskPanel;
                taskManager.OnSystemToast += ShowToast;
                taskManager.OnBgmMuteChanged += RefreshBgmButtonVisual;
            }
            if (voiceChatController != null)
            {
                voiceChatController.OnKeyStatusUpdated += HandleKeyStatusUpdated;
                voiceChatController.OnVoiceStatusChanged += HandleVoiceStatusChanged;
                voiceChatController.OnDialogueReceived += HandleDialogueReceived;
                HandleKeyStatusUpdated(voiceChatController.KeyStatusSummary);
            }
            if (RehabDataManager.Instance != null)
            {
                RehabDataManager.Instance.OnDataSaved += HandleDataSaved;
                HandleDataSaved(RehabDataManager.Instance.JsonFilePath);
            }

            if (sendTextButton != null) sendTextButton.onClick.AddListener(SendFromInputField);
            if (reloadKeysButton != null) reloadKeysButton.onClick.AddListener(() => voiceChatController?.ReloadSecrets());
            if (restartButton != null) restartButton.onClick.AddListener(() => taskManager?.RestartAllTasks());
            if (quickGreetButton != null) quickGreetButton.onClick.AddListener(() => voiceChatController?.SendTextMessage("阿狸你好呀，我是小奥！", "quick_button"));
            if (quickWhatToDoButton != null) quickWhatToDoButton.onClick.AddListener(() => voiceChatController?.SendTextMessage("阿狸，我现在不知道该做什么了，能帮帮我吗？", "quick_button"));
            if (quickWhereAppleButton != null) quickWhereAppleButton.onClick.AddListener(() => voiceChatController?.SendTextMessage("阿狸，红苹果在哪里呀？", "quick_button"));

            if (interactPromptRoot != null)
            {
                RectTransform prt = interactPromptRoot.GetComponent<RectTransform>();
                if (prt != null) _promptExpandedY = prt.anchoredPosition.y;
                interactPromptRoot.SetActive(false);
            }
            if (toastRoot != null) toastRoot.SetActive(false);

            EnsureCollapsibleControls();
            RefreshTaskPanel();
            RefreshCollapseVisuals();
            RefreshBgmButtonVisual(taskManager != null && taskManager.IsBgmMuted);
        }

        private void EnsureCollapsibleControls()
        {
            if (taskPanelRoot == null && taskCardBg != null) taskPanelRoot = taskCardBg.gameObject;
            if (statusPanelRoot == null && statusCardBg != null) statusPanelRoot = statusCardBg.gameObject;
            if (chatPanelRoot == null && chatCardBg != null) chatPanelRoot = chatCardBg.gameObject;

            Font font = ChineseFontHelper.GetChineseFont();

            // 1. 任务卡：标题栏右上角内置「收起 ▲」按钮 + 收起态迷你胶囊
            if (taskCollapseButton == null && taskPanelRoot != null)
            {
                Transform btnParent = taskHeaderBg != null ? taskHeaderBg.transform : taskPanelRoot.transform;
                if (taskHeaderBg != null && taskCountBadgeBg != null)
                {
                    RectTransform badgeRt = taskCountBadgeBg.rectTransform;
                    badgeRt.anchoredPosition = new Vector2(-94f, 0f);
                    badgeRt.sizeDelta = new Vector2(104f, 30f);
                }
                taskCollapseButton = CreateMiniPillButton(
                    btnParent, "BtnCollapseTask", "收起 ▲", font, 14,
                    new Color(0.24f, 0.54f, 0.40f, 0.94f), Color.white,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-10f, 0f), new Vector2(76f, 30f));
            }
            if (taskMiniExpandButton == null)
            {
                taskMiniExpandButton = CreateMiniPillButton(
                    transform, "TaskMiniPill", "☀ 任务 0/6 ▼", font, 16,
                    new Color(0.98f, 0.96f, 0.89f, 0.96f), _textDark,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(18f, -16f), new Vector2(168f, 42f));
                taskMiniExpandText = taskMiniExpandButton.GetComponentInChildren<Text>();
            }

            // 2. 右上角状态卡：内置「收起 ▲」按钮 + 收起态迷你胶囊
            if (statusCollapseButton == null && statusPanelRoot != null)
            {
                statusCollapseButton = CreateMiniPillButton(
                    statusPanelRoot.transform, "BtnCollapseStatus", "收起 ▲", font, 14,
                    new Color(0.35f, 0.52f, 0.64f, 0.92f), Color.white,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-18f, -18f), new Vector2(78f, 28f));
            }
            if (statusMiniExpandButton == null)
            {
                statusMiniExpandButton = CreateMiniPillButton(
                    transform, "StatusMiniPill", "● 设置 ▼", font, 16,
                    new Color(0.98f, 0.96f, 0.89f, 0.96f), _textDark,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-18f, -16f), new Vector2(126f, 42f));
                statusMiniExpandText = statusMiniExpandButton.GetComponentInChildren<Text>();
            }

            // 3. 底部阿狸对话卡：内置「收起 ▼」按钮 + 收起态底部迷你胶囊（带阿狸头像与实时短消息）
            if (chatCollapseButton == null && chatPanelRoot != null)
            {
                chatCollapseButton = CreateMiniPillButton(
                    chatPanelRoot.transform, "BtnCollapseChat", "收起 ▼", font, 14,
                    new Color(0.86f, 0.50f, 0.24f, 0.94f), Color.white,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-22f, -20f), new Vector2(82f, 28f));
            }
            if (chatMiniExpandButton == null)
            {
                chatMiniExpandButton = CreateMiniPillButton(
                    transform, "ChatMiniPill", _lastShortDialogue, font, 16,
                    new Color(0.99f, 0.97f, 0.91f, 0.96f), _textDark,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 14f), new Vector2(460f, 46f));
                chatMiniExpandText = chatMiniExpandButton.GetComponentInChildren<Text>();
                if (chatMiniExpandText != null)
                {
                    RectTransform trt = chatMiniExpandText.rectTransform;
                    trt.offsetMin = new Vector2(52f, 2f);
                    trt.offsetMax = new Vector2(-14f, -2f);
                    chatMiniExpandText.alignment = TextAnchor.MiddleLeft;
                }

                GameObject avObj = new GameObject("MiniAvatar");
                avObj.transform.SetParent(chatMiniExpandButton.transform, false);
                chatMiniAvatar = avObj.AddComponent<Image>();
                RectTransform avRt = avObj.GetComponent<RectTransform>();
                avRt.anchorMin = new Vector2(0f, 0.5f);
                avRt.anchorMax = new Vector2(0f, 0.5f);
                avRt.pivot = new Vector2(0f, 0.5f);
                avRt.anchoredPosition = new Vector2(8f, 0f);
                avRt.sizeDelta = new Vector2(34f, 34f);
                if (_aliAvatarSprite != null)
                {
                    chatMiniAvatar.sprite = _aliAvatarSprite;
                    chatMiniAvatar.preserveAspect = true;
                    chatMiniAvatar.color = Color.white;
                }
                else
                {
                    chatMiniAvatar.sprite = UIStyleHelper.GetCircleSprite();
                    chatMiniAvatar.color = _aliColor;
                }
            }

            // 4. 全局一键收起/展开按钮 + 温暖农场 BGM 音乐开关（同步支持 Tab / M 快捷键）
            if (toggleAllHudButton == null)
            {
                toggleAllHudButton = CreateMiniPillButton(
                    transform, "BtnToggleAllHud", "收起全部 (Tab)", font, 14,
                    new Color(0.20f, 0.42f, 0.34f, 0.90f), Color.white,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-154f, -18f), new Vector2(126f, 36f));
                toggleAllHudText = toggleAllHudButton.GetComponentInChildren<Text>();
            }
            if (bgmToggleButton == null)
            {
                bgmToggleButton = CreateMiniPillButton(
                    transform, "BtnToggleBgm", "♪ 音乐开 (M)", font, 14,
                    new Color(0.86f, 0.56f, 0.22f, 0.92f), Color.white,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-288f, -18f), new Vector2(110f, 36f));
                bgmToggleText = bgmToggleButton.GetComponentInChildren<Text>();
            }

            // 绑定点击事件
            if (taskCollapseButton != null) taskCollapseButton.onClick.AddListener(() => SetTaskCollapsed(true));
            if (taskMiniExpandButton != null) taskMiniExpandButton.onClick.AddListener(() => SetTaskCollapsed(false));
            if (statusCollapseButton != null) statusCollapseButton.onClick.AddListener(() => SetStatusCollapsed(true));
            if (statusMiniExpandButton != null) statusMiniExpandButton.onClick.AddListener(() => SetStatusCollapsed(false));
            if (chatCollapseButton != null) chatCollapseButton.onClick.AddListener(() => SetChatCollapsed(true));
            if (chatMiniExpandButton != null) chatMiniExpandButton.onClick.AddListener(() => SetChatCollapsed(false));
            if (toggleAllHudButton != null) toggleAllHudButton.onClick.AddListener(ToggleAllPanelsCollapsed);
            if (bgmToggleButton != null) bgmToggleButton.onClick.AddListener(() => taskManager?.ToggleBgmMute());
        }

        private void RefreshBgmButtonVisual(bool muted)
        {
            if (bgmToggleText != null)
            {
                bgmToggleText.text = muted ? "♪ 静音 (M)" : "♪ 音乐开 (M)";
            }
            if (bgmToggleButton != null)
            {
                Image img = bgmToggleButton.GetComponent<Image>();
                if (img != null)
                {
                    img.color = muted
                        ? new Color(0.50f, 0.54f, 0.52f, 0.88f)
                        : new Color(0.86f, 0.56f, 0.22f, 0.92f);
                }
            }
        }

        private static Button CreateMiniPillButton(
            Transform parent, string name, string label, Font font, int fontSize,
            Color bgColor, Color textColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            UIStyleHelper.ApplyPillStyle(img, bgColor, true);
            Button btn = obj.AddComponent<Button>();

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(obj.transform, false);
            Text txt = txtObj.AddComponent<Text>();
            txt.font = font;
            txt.text = label;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = textColor;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform trt = txtObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 2f);
            trt.offsetMax = new Vector2(-8f, -2f);

            return btn;
        }

        public void SetTaskCollapsed(bool collapsed)
        {
            _taskCollapsed = collapsed;
            RefreshCollapseVisuals();
        }

        public void SetStatusCollapsed(bool collapsed)
        {
            _statusCollapsed = collapsed;
            RefreshCollapseVisuals();
        }

        public void SetChatCollapsed(bool collapsed)
        {
            _chatCollapsed = collapsed;
            RefreshCollapseVisuals();
        }

        public void ToggleAllPanelsCollapsed()
        {
            bool allCollapsed = _taskCollapsed && _statusCollapsed && _chatCollapsed;
            bool next = !allCollapsed;
            _taskCollapsed = next;
            _statusCollapsed = next;
            _chatCollapsed = next;
            RefreshCollapseVisuals();
        }

        private void RefreshCollapseVisuals()
        {
            if (taskPanelRoot != null) taskPanelRoot.SetActive(!_taskCollapsed);
            if (taskMiniExpandButton != null) taskMiniExpandButton.gameObject.SetActive(_taskCollapsed);

            if (statusPanelRoot != null) statusPanelRoot.SetActive(!_statusCollapsed);
            if (statusMiniExpandButton != null) statusMiniExpandButton.gameObject.SetActive(_statusCollapsed);

            if (chatPanelRoot != null) chatPanelRoot.SetActive(!_chatCollapsed);
            if (chatMiniExpandButton != null) chatMiniExpandButton.gameObject.SetActive(_chatCollapsed);

            // 动态调整「全收画面 (Tab)」与「音乐开关 (M)」胶囊的位置，避免与展开态右上角面板重叠
            float statusW = 420f;
            if (statusPanelRoot != null)
            {
                RectTransform srt = statusPanelRoot.GetComponent<RectTransform>();
                if (srt != null && srt.sizeDelta.x > 100f) statusW = srt.sizeDelta.x;
            }
            float toggleOffsetX = _statusCollapsed ? -154f : -(statusW + 30f);

            if (toggleAllHudButton != null)
            {
                RectTransform rt = toggleAllHudButton.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchoredPosition = new Vector2(toggleOffsetX, -18f);
                }
            }
            if (bgmToggleButton != null)
            {
                RectTransform brt = bgmToggleButton.GetComponent<RectTransform>();
                if (brt != null)
                {
                    // 展开态下排在「收起全部」正下方，收起态下并排在「展开界面」左侧，绝不碰顶部 Toast
                    brt.anchoredPosition = _statusCollapsed
                        ? new Vector2(toggleOffsetX - 134f, -18f)
                        : new Vector2(toggleOffsetX, -62f);
                }
            }
            if (toggleAllHudText != null)
            {
                bool allCollapsed = _taskCollapsed && _statusCollapsed && _chatCollapsed;
                toggleAllHudText.text = allCollapsed ? "展开界面 (Tab)" : "收起全部 (Tab)";
            }

            // 对话卡收起时，把交互提示条降到底部迷你条正上方，不挡中间农场视野
            if (interactPromptRoot != null)
            {
                RectTransform prt = interactPromptRoot.GetComponent<RectTransform>();
                if (prt != null)
                {
                    prt.anchoredPosition = new Vector2(0f, _chatCollapsed ? 72f : _promptExpandedY);
                }
            }
        }

        private void Update()
        {
            if (toastRoot != null && toastRoot.activeSelf)
            {
                if (Time.time >= _toastHideAt)
                {
                    toastRoot.SetActive(false);
                }
                else if (_toastPopTimer > 0f)
                {
                    _toastPopTimer = Mathf.Max(0f, _toastPopTimer - Time.deltaTime);
                    float p = 1f - (_toastPopTimer / 0.28f);
                    float s = 0.86f + Mathf.Sin(p * Mathf.PI * 0.82f) * 0.18f;
                    toastRoot.transform.localScale = Vector3.one * Mathf.Lerp(s, 1f, p);
                }
                else
                {
                    toastRoot.transform.localScale = Vector3.one;
                }
            }

            if (interactPromptRoot != null && interactPromptRoot.activeSelf)
            {
                float promptBreath = 1f + 0.032f * Mathf.Sin(Time.time * 4.4f);
                interactPromptRoot.transform.localScale = Vector3.one * promptBreath;
            }

            if (_avatarPopTimer > 0f && speakerAvatarBg != null)
            {
                _avatarPopTimer = Mathf.Max(0f, _avatarPopTimer - Time.deltaTime);
                float p = 1f - (_avatarPopTimer / 0.30f);
                float bump = 1f + Mathf.Sin(p * Mathf.PI) * 0.12f;
                speakerAvatarBg.transform.localScale = Vector3.one * bump;
            }

            // 进度条平滑动画
            if (taskProgressFill != null)
            {
                RectTransform fillRt = taskProgressFill.rectTransform;
                float current = fillRt.anchorMax.x;
                float next = Mathf.Lerp(current, _targetProgressFill, Time.deltaTime * 8f);
                fillRt.anchorMax = new Vector2(Mathf.Clamp01(next), 1f);
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                bool typing = fallbackInputField != null && fallbackInputField.isFocused;
                if (typing && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                {
                    SendFromInputField();
                }
                else if (!typing && kb.tabKey.wasPressedThisFrame)
                {
                    ToggleAllPanelsCollapsed();
                }
                else if (!typing && kb.mKey.wasPressedThisFrame)
                {
                    taskManager?.ToggleBgmMute();
                }
            }
        }

        private void SendFromInputField()
        {
            if (fallbackInputField == null || voiceChatController == null) return;
            string text = fallbackInputField.text;
            if (string.IsNullOrWhiteSpace(text)) return;
            fallbackInputField.text = "";
            voiceChatController.SendTextMessage(text, "text");
        }

        private void RefreshTaskPanel()
        {
            if (taskManager == null) return;

            int total = FarmTaskManager.TotalTaskCount;
            int doneCount = taskManager.CompletedTaskCount;
            _targetProgressFill = Mathf.Clamp01((float)doneCount / total);

            if (taskCountBadgeText != null)
            {
                taskCountBadgeText.text = taskManager.AllTasksCompleted ? "★ 全部完成" : $"{doneCount} / {total}";
            }
            if (taskMiniExpandText != null)
            {
                taskMiniExpandText.text = taskManager.AllTasksCompleted ? "★ 任务完成 ▼" : $"☀ 任务 {doneCount}/{total} ▼";
            }
            if (taskCountBadgeBg != null)
            {
                taskCountBadgeBg.color = taskManager.AllTasksCompleted ? _badgeDone : _badgePending;
            }

            int target = taskManager.targetAppleCount;
            int pickedShown = Mathf.Min(taskManager.TotalPickedApples, target);
            int deliveredShown = Mathf.Min(taskManager.ApplesDelivered, target);

            string pickExtra = taskManager.TotalPickedApples > target ? $"（共采 {taskManager.TotalPickedApples}）" : "";
            string deliverExtra = taskManager.ApplesDelivered > target ? $"（共放 {taskManager.ApplesDelivered}）" : "";

            string sowText = taskManager.TaskSowPatchDone
                ? "2. 拿种子袋在右侧花田完成播种"
                : (taskManager.HasSeedBag ? "2. 提种子袋去花田按 E 播种（已拿袋）" : "2. 拿种子袋去右侧花田按 E 播种");

            string bloomText = taskManager.TaskBloomPatchDone
                ? "3. 提水壶浇水让花田盛开"
                : (!taskManager.TaskSowPatchDone
                    ? "3. 播完种后拿水壶浇水开花"
                    : (taskManager.HasWateringCan ? "3. 提水壶去花田按 E 浇水开花！" : "3. 去拿小水壶给花田浇水开花"));

            UpdateTaskRow(0, taskManager.TaskGreetDone, "1. 按住 V 键向阿狸打招呼");
            UpdateTaskRow(1, taskManager.TaskSowPatchDone, sowText);
            UpdateTaskRow(2, taskManager.TaskBloomPatchDone, bloomText);
            UpdateTaskRow(3, taskManager.TaskPickDone, $"4. 采摘成熟红苹果  {pickedShown}/{target}{pickExtra}");
            UpdateTaskRow(4, taskManager.TaskDeliverDone, $"5. 把苹果放进阿狸身旁的果篮  {deliveredShown}/{target}{deliverExtra}");
            UpdateTaskRow(5, taskManager.TaskWindmillDone, "6. 按 E 让果园入口大风车加速转动");

            if (statsText != null)
            {
                string toolState = taskManager.HasWateringCan
                    ? (taskManager.HasSeedBag ? "种子袋+水壶" : "小水壶")
                    : (taskManager.HasSeedBag ? "花种子袋" : "空手");
                statsText.text = $"手持：{toolState}   ·   背包红苹果：{taskManager.ApplesInBag} 个   ·   求助：{taskManager.TotalHelpCount} 次\nWASD 移动   ·   E 拿道具/播种/浇花/采摘/转风车   ·   按住 V 说话";
            }
        }

        private void UpdateTaskRow(int index, bool completed, string title)
        {
            if (index < 0 || index >= FarmTaskManager.TotalTaskCount) return;
            if (index < taskRowBgs.Length && taskRowBgs[index] != null)
            {
                taskRowBgs[index].color = completed ? _rowDoneBg : _rowPendingBg;
            }
            if (index < taskBadgeBgs.Length && taskBadgeBgs[index] != null)
            {
                taskBadgeBgs[index].color = completed ? _badgeDone : _badgePending;
            }
            if (index < taskBadgeTexts.Length && taskBadgeTexts[index] != null)
            {
                taskBadgeTexts[index].text = completed ? "✓ 已完成" : "● 待完成";
            }
            if (index < taskTitleTexts.Length && taskTitleTexts[index] != null)
            {
                taskTitleTexts[index].text = title;
                taskTitleTexts[index].color = completed ? _textDone : _textDark;
            }
        }

        private void HandleInteractPromptChanged(string prompt)
        {
            if (interactPromptRoot == null || interactPromptText == null) return;
            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            interactPromptRoot.SetActive(hasPrompt);
            if (hasPrompt)
            {
                interactPromptText.text = "▸ " + prompt;
            }
        }

        private void ShowToast(string message)
        {
            if (toastRoot == null || toastText == null) return;
            toastText.text = "★ " + message;
            toastRoot.SetActive(true);
            _toastHideAt = Time.time + 4.5f;
            _toastPopTimer = 0.28f;
        }

        private void HandleKeyStatusUpdated(string status)
        {
            if (keyStatusText != null)
            {
                keyStatusText.text = status;
            }
            if (keyStatusDot != null)
            {
                bool ready = status != null && status.Contains("已就绪");
                keyStatusDot.color = ready ? _badgeDone : _badgePending;
            }
        }

        private void HandleDataSaved(string path)
        {
            if (archiveStatusText != null)
            {
                archiveStatusText.text = "档案已同步：database/rehab_archive.json";
            }
        }

        private void HandleVoiceStatusChanged(string status, bool recording)
        {
            if (voiceStatusText != null)
            {
                voiceStatusText.text = (recording ? "● 录音中 · " : "● 语音交互 · ") + status;
            }
            if (voiceIndicatorBg != null)
            {
                voiceIndicatorBg.color = recording ? _recordingVoiceColor : _idleVoiceColor;
            }
            if (chatMiniExpandText != null && recording)
            {
                chatMiniExpandText.text = "● 正在录音中... 松开 V 键发送给阿狸";
            }
        }

        private void HandleDialogueReceived(string speaker, string content)
        {
            bool isPlayer = speaker == "小奥";
            ApplySpeakerAvatarVisual(isPlayer);
            _avatarPopTimer = 0.30f;
            if (dialogueSpeakerText != null)
            {
                dialogueSpeakerText.text = isPlayer ? "小奥（你说）" : "阿狸（AI 陪伴伙伴）";
                dialogueSpeakerText.color = isPlayer ? _xiaoAoColor : _aliColor;
            }
            if (dialogueBodyText != null)
            {
                dialogueBodyText.text = content;
            }

            string brief = content ?? "";
            if (brief.Length > 22) brief = brief.Substring(0, 22) + "…";
            _lastShortDialogue = $"{(isPlayer ? "小奥" : "阿狸")}：{brief}  ▲";
            if (chatMiniExpandText != null)
            {
                chatMiniExpandText.text = _lastShortDialogue;
            }
            if (chatMiniAvatar != null)
            {
                Sprite portrait = isPlayer ? _xiaoAoAvatarSprite : _aliAvatarSprite;
                if (portrait != null)
                {
                    chatMiniAvatar.sprite = portrait;
                    chatMiniAvatar.color = Color.white;
                }
            }
        }
    }
}

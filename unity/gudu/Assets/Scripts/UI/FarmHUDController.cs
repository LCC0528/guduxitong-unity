using System.Collections.Generic;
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

        [Header("7 Task Rows")]
        public Image[] taskRowBgs = new Image[7];
        public Image[] taskIconImages = new Image[7];
        public Image[] taskBadgeBgs = new Image[7];
        public Text[] taskBadgeTexts = new Text[7];
        public Text[] taskTitleTexts = new Text[7];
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
        public Button profileManagerButton;
        public Text profileManagerButtonText;

        public static bool IsProfileModalOpen { get; private set; }

        private GameObject _profileModalOverlay;
        private Text _modalActiveInfoText;
        private Transform _modalListContent;
        private InputField _newProfileNameInput;
        private InputField _newProfileAgeInput;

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
            "ui_icon_task_windmill",
            "ui_icon_task_basket"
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
                RehabDataManager.Instance.OnBackendStatusChanged += BackendChanged;
                RehabDataManager.Instance.OnDataSaved += HandleDataSaved;
                RehabDataManager.Instance.OnActiveProfileChanged += HandleActiveProfileChanged;
                HandleDataSaved(RehabDataManager.Instance.JsonFilePath);
            }

            if (sendTextButton != null) sendTextButton.onClick.AddListener(SendFromInputField);
            if (reloadKeysButton != null) reloadKeysButton.onClick.AddListener(() => voiceChatController?.ReloadSecrets());
            if (restartButton != null) restartButton.onClick.AddListener(() =>
            {
                RehabDataManager.Instance?.BeginTrainingSession();
                taskManager?.RestartAllTasks();
            });
            if (quickGreetButton != null) quickGreetButton.onClick.AddListener(() =>
            {
                string playerName = RehabDataManager.Instance != null ? RehabDataManager.Instance.ActiveNickname : "小奥";
                voiceChatController?.SendTextMessage($"阿狸你好呀，我是{playerName}！", "quick_button");
            });
            if (quickWhatToDoButton != null) quickWhatToDoButton.onClick.AddListener(() => voiceChatController?.SendTextMessage("阿狸，我现在不知道该做什么了，能帮帮我吗？", "quick_button"));
            if (quickWhereAppleButton != null) quickWhereAppleButton.onClick.AddListener(() => voiceChatController?.SendTextMessage("阿狸，红苹果在哪里呀？", "quick_button"));

            if (interactPromptRoot != null)
            {
                RectTransform prt = interactPromptRoot.GetComponent<RectTransform>();
                if (prt != null) _promptExpandedY = prt.anchoredPosition.y;
                interactPromptRoot.SetActive(false);
            }
            if (toastRoot != null) toastRoot.SetActive(false);

            IsProfileModalOpen = false;
            EnsureCollapsibleControls();
            ApplyCleanLayoutPolish();
            RefreshTaskPanel();
            RefreshCollapseVisuals();
            RefreshBgmButtonVisual(taskManager != null && taskManager.IsBgmMuted);
            SyncActiveProfileVisuals();
        }

        private void OnDestroy()
        {
            IsProfileModalOpen = false;
            if (RehabDataManager.Instance != null)
            {
                RehabDataManager.Instance.OnBackendStatusChanged -= BackendChanged;
                RehabDataManager.Instance.OnDataSaved -= HandleDataSaved;
                RehabDataManager.Instance.OnActiveProfileChanged -= HandleActiveProfileChanged;
            }
            if (taskManager != null)
            {
                taskManager.OnTaskStateChanged -= RefreshTaskPanel;
                taskManager.OnSystemToast -= ShowToast;
                taskManager.OnBgmMuteChanged -= RefreshBgmButtonVisual;
            }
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
                    transform, "TaskMiniPill", "☀ 任务 ▼", font, 16,
                    new Color(0.98f, 0.96f, 0.89f, 0.96f), _textDark,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(18f, -16f), new Vector2(168f, 42f));
                taskMiniExpandText = taskMiniExpandButton.GetComponentInChildren<Text>();
            }

            // 2. 右上角状态卡：内置「收起 ▲」按钮 + 收起态迷你胶囊
            if (statusCollapseButton == null && statusPanelRoot != null)
            {
                statusCollapseButton = CreateMiniPillButton(
                    statusPanelRoot.transform, "BtnCollapseStatus", "收起 ▲", font, 13,
                    new Color(0.35f, 0.52f, 0.64f, 0.92f), Color.white,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-16f, -17f), new Vector2(74f, 26f));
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

            // 4. 全局一键收起/展开按钮 + 温暖农场 BGM 音乐开关 + 档案管理按钮（统一宽 132px 对齐）
            if (toggleAllHudButton == null)
            {
                toggleAllHudButton = CreateMiniPillButton(
                    transform, "BtnToggleAllHud", "收起全部 (Tab)", font, 14,
                    new Color(0.20f, 0.42f, 0.34f, 0.90f), Color.white,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-154f, -18f), new Vector2(132f, 34f));
                toggleAllHudText = toggleAllHudButton.GetComponentInChildren<Text>();
            }
            if (bgmToggleButton == null)
            {
                bgmToggleButton = CreateMiniPillButton(
                    transform, "BtnToggleBgm", "♪ 音乐开 (M)", font, 14,
                    new Color(0.86f, 0.56f, 0.22f, 0.92f), Color.white,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-294f, -18f), new Vector2(132f, 34f));
                bgmToggleText = bgmToggleButton.GetComponentInChildren<Text>();
            }
            if (profileManagerButton == null)
            {
                profileManagerButton = CreateMiniPillButton(
                    transform, "BtnProfileManager", "◆ 小奥 · 档案", font, 14,
                    new Color(0.24f, 0.52f, 0.78f, 0.94f), Color.white,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-434f, -18f), new Vector2(132f, 34f));
                profileManagerButtonText = profileManagerButton.GetComponentInChildren<Text>();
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
            if (profileManagerButton != null) profileManagerButton.onClick.AddListener(() => OpenProfileModal(true));
        }

        private void OpenProfileModal(bool open)
        {
            if (open && _profileModalOverlay == null)
            {
                BuildProfileModalUI();
            }
            if (_profileModalOverlay != null)
            {
                _profileModalOverlay.SetActive(open);
                if (open)
                {
                    _profileModalOverlay.transform.SetAsLastSibling();
                    RefreshProfileModalList();
                }
            }
            IsProfileModalOpen = open;
        }

        private void BuildProfileModalUI()
        {
            Font font = ChineseFontHelper.GetChineseFont();

            // 半透明暖暗遮罩层
            _profileModalOverlay = new GameObject("ProfileModalOverlay");
            _profileModalOverlay.transform.SetParent(transform, false);
            Image overlayImg = _profileModalOverlay.AddComponent<Image>();
            overlayImg.color = new Color(0.08f, 0.12f, 0.10f, 0.56f);
            RectTransform ovRt = _profileModalOverlay.GetComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;

            // 中央绘本圆角弹窗卡片
            GameObject cardObj = new GameObject("ProfileModalCard");
            cardObj.transform.SetParent(_profileModalOverlay.transform, false);
            Image cardImg = cardObj.AddComponent<Image>();
            UIStyleHelper.ApplyIllustratedCardStyle(cardImg, 0.99f, true);
            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(700f, 540f);

            // 顶部标题横幅
            GameObject headerObj = new GameObject("ModalHeader");
            headerObj.transform.SetParent(cardObj.transform, false);
            Image headerImg = headerObj.AddComponent<Image>();
            UIStyleHelper.ApplyHeaderBannerStyle(headerImg, _headerSage);
            RectTransform hRt = headerObj.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.offsetMin = new Vector2(22f, -70f);
            hRt.offsetMax = new Vector2(-22f, -20f);

            CreateModalText(headerObj.transform, "Title", "◆ 玩家个人档案管理（多人独立存储 · 绝不串档）", font, 19, FontStyle.Bold,
                new Color(0.16f, 0.44f, 0.30f, 1f), new Vector2(18f, -9f), new Vector2(520f, 32f), TextAnchor.MiddleLeft);

            Button closeBtn = CreateMiniPillButton(
                headerObj.transform, "BtnCloseModal", "关闭 ✕", font, 15,
                new Color(0.76f, 0.36f, 0.30f, 0.95f), Color.white,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-10f, 0f), new Vector2(84f, 32f));
            closeBtn.onClick.AddListener(() => OpenProfileModal(false));

            // 当前活跃档案状态条 + 快捷导出/清空操作
            GameObject infoStrip = new GameObject("ActiveInfoStrip");
            infoStrip.transform.SetParent(cardObj.transform, false);
            Image infoImg = infoStrip.AddComponent<Image>();
            UIStyleHelper.ApplyCardStyle(infoImg, new Color(0.94f, 0.97f, 0.93f, 0.98f), false, new Color(0.76f, 0.86f, 0.78f, 0.8f));
            RectTransform infoRt = infoStrip.GetComponent<RectTransform>();
            infoRt.anchorMin = new Vector2(0f, 1f);
            infoRt.anchorMax = new Vector2(1f, 1f);
            infoRt.pivot = new Vector2(0.5f, 1f);
            infoRt.offsetMin = new Vector2(24f, -150f);
            infoRt.offsetMax = new Vector2(-24f, -80f);

            _modalActiveInfoText = CreateModalText(infoStrip.transform, "ActiveInfoText", "", font, 15, FontStyle.Bold,
                _textDark, new Vector2(14f, -8f), new Vector2(624f, 24f), TextAnchor.MiddleLeft);

            Button exportBtn = CreateMiniPillButton(
                infoStrip.transform, "BtnExportSession", "↗ 导出本轮档案", font, 14,
                new Color(0.22f, 0.58f, 0.42f, 1f), Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(14f, 8f), new Vector2(152f, 30f));
            exportBtn.onClick.AddListener(() =>
            {
                string path = RehabDataManager.Instance?.ExportCurrentSessionSnapshot();
                if (!string.IsNullOrEmpty(path))
                {
                    string shortFile = ShortenMiddle(System.IO.Path.GetFileName(path), 36);
                    ShowToast($"已导出：{shortFile}（点「打开导出文件夹」直达）");
                }
                else
                {
                    ShowToast("导出失败，请检查读写权限");
                }
            });

            Button openDirBtn = CreateMiniPillButton(
                infoStrip.transform, "BtnOpenExportsDir", "▤ 打开导出文件夹", font, 14,
                new Color(0.24f, 0.54f, 0.78f, 1f), Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(176f, 8f), new Vector2(162f, 30f));
            openDirBtn.onClick.AddListener(() => RehabDataManager.Instance?.OpenExportsFolder());

            Button dashboard = CreateMiniPillButton(
                infoStrip.transform, "BtnDashboard", "打开网页评估看板", font, 14,
                new Color(0.22f, 0.49f, 0.51f, 1f), Color.white,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(348f, 8f), new Vector2(144f, 30f));
            dashboard.onClick.AddListener(() => RehabDataManager.Instance?.OpenWebDashboard());

            Button clearBtn = CreateMiniPillButton(
                infoStrip.transform, "BtnClearCurrent", "↺ 清空当前记录", font, 14,
                new Color(0.86f, 0.52f, 0.24f, 1f), Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(502f, 8f), new Vector2(136f, 30f));
            clearBtn.onClick.AddListener(() =>
            {
                RehabDataManager.Instance?.ResetCurrentProfileArchive();
                taskManager?.RestartAllTasks();
                voiceChatController?.ResetConversationForActiveProfile();
                RefreshProfileModalList();
                ShowToast($"已清空「{RehabDataManager.Instance?.ActiveNickname}」的历史记录，重新开始干净档案！");
            });

            // 已保存玩家档案列表（带 ScrollRect，支持多人滑动）
            CreateModalText(cardObj.transform, "ListTitle", "已保存的玩家档案（点击「切换」即自动隔离记录并重开本轮农场）：", font, 15, FontStyle.Bold,
                new Color(0.32f, 0.38f, 0.34f, 1f), new Vector2(26f, -158f), new Vector2(640f, 24f), TextAnchor.MiddleLeft);

            GameObject scrollObj = new GameObject("ProfileListScroll");
            scrollObj.transform.SetParent(cardObj.transform, false);
            Image scrollBg = scrollObj.AddComponent<Image>();
            UIStyleHelper.ApplyCardStyle(scrollBg, new Color(0.97f, 0.96f, 0.92f, 0.95f), false, new Color(0.84f, 0.80f, 0.72f, 0.7f));
            scrollObj.AddComponent<RectMask2D>();
            ScrollRect scroll = scrollObj.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 28f;
            RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 1f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.pivot = new Vector2(0.5f, 1f);
            scrollRt.offsetMin = new Vector2(24f, -396f);
            scrollRt.offsetMax = new Vector2(-24f, -186f);

            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(scrollObj.transform, false);
            RectTransform contentRt = contentObj.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup vlg = contentObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            ContentSizeFitter csf = contentObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = contentRt;
            _modalListContent = contentObj.transform;

            // 底部：新建玩家档案表单
            CreateModalText(cardObj.transform, "CreateTitle", "＋ 新建小朋友专属档案（自动生成独立 user_uid，导入网页绝不串档）：", font, 15, FontStyle.Bold,
                new Color(0.20f, 0.48f, 0.34f, 1f), new Vector2(26f, -408f), new Vector2(640f, 24f), TextAnchor.MiddleLeft);

            _newProfileNameInput = CreateModalInputField(cardObj.transform, "NewProfileName", "输入孩子昵称（如：小明）",
                font, new Vector2(24f, -438f), new Vector2(310f, 42f));
            _newProfileAgeInput = CreateModalInputField(cardObj.transform, "NewProfileAge", "年龄(7)",
                font, new Vector2(346f, -438f), new Vector2(102f, 42f));
            _newProfileAgeInput.contentType = InputField.ContentType.IntegerNumber;

            Button createBtn = CreateMiniPillButton(
                cardObj.transform, "BtnCreateProfile", "＋ 新建并切换", font, 16,
                new Color(0.20f, 0.58f, 0.39f, 1f), Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(460f, -438f), new Vector2(216f, 42f));
            createBtn.onClick.AddListener(HandleCreateProfileClicked);

            CreateModalText(cardObj.transform, "TipText", "提示：所有个人档案保存在 database/profiles/ 目录，可在网页端「导入 Unity 档案」直接选择对应文件。", font, 13, FontStyle.Normal,
                new Color(0.45f, 0.50f, 0.46f, 1f), new Vector2(26f, -490f), new Vector2(648f, 28f), TextAnchor.MiddleLeft);
        }

        private void HandleCreateProfileClicked()
        {
            if (RehabDataManager.Instance == null) return;
            string nickname = _newProfileNameInput != null ? _newProfileNameInput.text.Trim() : "";
            if (string.IsNullOrEmpty(nickname))
            {
                ShowToast("请先输入新玩家的昵称哦～");
                return;
            }
            int age = 7;
            if (_newProfileAgeInput != null && int.TryParse(_newProfileAgeInput.text.Trim(), out int parsedAge))
            {
                age = Mathf.Clamp(parsedAge, 2, 18);
            }

            PlayerProfileEntry created = RehabDataManager.Instance.CreateAndSwitchProfile(nickname, age);
            if (_newProfileNameInput != null) _newProfileNameInput.text = "";
            if (_newProfileAgeInput != null) _newProfileAgeInput.text = "";

            taskManager?.RestartAllTasks();
            voiceChatController?.ResetConversationForActiveProfile();
            OpenProfileModal(false);
            ShowToast($"已新建并切换至「{created.nickname}」的专属干净档案！");
        }

        private void RefreshProfileModalList()
        {
            RehabDataManager dm = RehabDataManager.Instance;
            if (dm == null) return;

            if (_modalActiveInfoText != null)
            {
                _modalActiveInfoText.text = $"当前玩家：{dm.ActiveNickname}（{dm.ActiveProfile?.age ?? 7}岁 · {dm.ActiveUserUid}）  |  {dm.GetArchiveRelativeDisplayPath()}";
            }

            if (_modalListContent == null) return;
            for (int i = _modalListContent.childCount - 1; i >= 0; i--)
            {
                Destroy(_modalListContent.GetChild(i).gameObject);
            }

            Font font = ChineseFontHelper.GetChineseFont();
            IReadOnlyList<PlayerProfileEntry> list = dm.Profiles;
            bool canDelete = list.Count > 1;

            for (int i = 0; i < list.Count; i++)
            {
                PlayerProfileEntry entry = list[i];
                if (entry == null) continue;
                bool isActive = entry.user_uid == dm.ActiveUserUid;
                dm.GetProfileSummaryCounts(entry.user_uid, out int tCnt, out int dCnt);

                GameObject rowObj = new GameObject($"ProfileRow_{i}");
                rowObj.transform.SetParent(_modalListContent, false);
                Image rowImg = rowObj.AddComponent<Image>();
                UIStyleHelper.ApplyCardStyle(
                    rowImg,
                    isActive ? new Color(0.88f, 0.96f, 0.90f, 1f) : new Color(0.99f, 0.98f, 0.95f, 1f),
                    false,
                    isActive ? new Color(0.24f, 0.66f, 0.44f, 0.9f) : new Color(0.84f, 0.80f, 0.72f, 0.65f));
                RectTransform rrt = rowObj.GetComponent<RectTransform>();
                rrt.sizeDelta = new Vector2(0f, 48f);

                string label = $"{entry.nickname}（{entry.age}岁）  ·  ID: {entry.user_uid}  ·  {tCnt}条任务 / {dCnt}条对话";
                CreateModalText(rowObj.transform, "Info", label, font, 15, FontStyle.Bold,
                    isActive ? _textDone : _textDark, new Vector2(14f, -9f), new Vector2(440f, 30f), TextAnchor.MiddleLeft);

                string uidCopy = entry.user_uid;
                string nameCopy = entry.nickname;

                if (isActive)
                {
                    Button activeTag = CreateMiniPillButton(
                        rowObj.transform, "ActiveBadge", "✓ 当前档案", font, 14,
                        _badgeDone, Color.white,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                        new Vector2(canDelete ? -86f : -12f, 0f), new Vector2(96f, 30f));
                    activeTag.interactable = false;
                }
                else
                {
                    Button swBtn = CreateMiniPillButton(
                        rowObj.transform, "BtnSwitch", "切换", font, 14,
                        new Color(0.24f, 0.54f, 0.80f, 1f), Color.white,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                        new Vector2(canDelete ? -86f : -12f, 0f), new Vector2(76f, 30f));
                    swBtn.onClick.AddListener(() =>
                    {
                        if (dm.SwitchProfile(uidCopy))
                        {
                            taskManager?.RestartAllTasks();
                            voiceChatController?.ResetConversationForActiveProfile();
                            OpenProfileModal(false);
                            ShowToast($"已切换至「{nameCopy}」的专属档案！");
                        }
                    });
                }

                if (canDelete)
                {
                    Button delBtn = CreateMiniPillButton(
                        rowObj.transform, "BtnDelete", "删除", font, 14,
                        new Color(0.82f, 0.36f, 0.32f, 0.92f), Color.white,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                        new Vector2(-12f, 0f), new Vector2(64f, 30f));
                    delBtn.onClick.AddListener(() =>
                    {
                        bool wasActive = uidCopy == dm.ActiveUserUid;
                        if (dm.DeleteProfile(uidCopy))
                        {
                            if (wasActive)
                            {
                                taskManager?.RestartAllTasks();
                                voiceChatController?.ResetConversationForActiveProfile();
                            }
                            RefreshProfileModalList();
                            ShowToast($"已删除「{nameCopy}」的档案");
                        }
                    });
                }
            }
        }

        private static Text CreateModalText(
            Transform parent, string name, string content, Font font, int fontSize, FontStyle style,
            Color color, Vector2 topLeftOffset, Vector2 size, TextAnchor align)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;
            return txt;
        }

        private static InputField CreateModalInputField(
            Transform parent, string name, string placeholderText, Font font, Vector2 topLeftOffset, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image bg = obj.AddComponent<Image>();
            UIStyleHelper.ApplyCardStyle(bg, new Color(0.96f, 0.97f, 0.94f, 1f), false, new Color(0.76f, 0.82f, 0.76f, 0.95f));
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;

            GameObject phObj = new GameObject("Placeholder");
            phObj.transform.SetParent(obj.transform, false);
            Text ph = phObj.AddComponent<Text>();
            ph.font = font;
            ph.text = placeholderText;
            ph.fontSize = 15;
            ph.color = new Color(0.48f, 0.54f, 0.50f, 0.9f);
            ph.alignment = TextAnchor.MiddleLeft;
            RectTransform phRt = phObj.GetComponent<RectTransform>();
            phRt.anchorMin = Vector2.zero;
            phRt.anchorMax = Vector2.one;
            phRt.offsetMin = new Vector2(12f, 4f);
            phRt.offsetMax = new Vector2(-12f, -4f);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(obj.transform, false);
            Text txt = txtObj.AddComponent<Text>();
            txt.font = font;
            txt.text = "";
            txt.fontSize = 16;
            txt.color = new Color(0.16f, 0.22f, 0.19f, 1f);
            txt.alignment = TextAnchor.MiddleLeft;
            txt.supportRichText = false;
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(12f, 4f);
            txtRt.offsetMax = new Vector2(-12f, -4f);

            InputField field = obj.AddComponent<InputField>();
            field.textComponent = txt;
            field.placeholder = ph;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

        private void HandleActiveProfileChanged(PlayerProfileEntry profile)
        {
            SyncActiveProfileVisuals();
            if (_profileModalOverlay != null && _profileModalOverlay.activeSelf)
            {
                RefreshProfileModalList();
            }
        }

        /// <summary>
        /// 运行时自动修正右上角状态卡与顶部 Toast 的间距、单行自适应与防重叠，无需重新生成场景即刻生效。
        /// </summary>
        private void ApplyCleanLayoutPolish()
        {
            if (statusPanelRoot != null)
            {
                RectTransform srt = statusPanelRoot.GetComponent<RectTransform>();
                if (srt != null)
                {
                    srt.anchoredPosition = new Vector2(-18f, -16f);
                    srt.sizeDelta = new Vector2(436f, 156f);
                }
            }

            if (keyStatusDot != null)
            {
                RectTransform drt = keyStatusDot.rectTransform;
                drt.anchoredPosition = new Vector2(20f, -25f);
                drt.sizeDelta = new Vector2(12f, 12f);
            }

            if (keyStatusText != null)
            {
                RectTransform krt = keyStatusText.rectTransform;
                krt.anchoredPosition = new Vector2(38f, -17f);
                krt.sizeDelta = new Vector2(298f, 28f);
                keyStatusText.fontSize = 15;
                keyStatusText.alignment = TextAnchor.MiddleLeft;
                keyStatusText.resizeTextForBestFit = true;
                keyStatusText.resizeTextMinSize = 11;
                keyStatusText.resizeTextMaxSize = 15;
                keyStatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
                keyStatusText.verticalOverflow = VerticalWrapMode.Truncate;
            }

            if (archiveStatusText != null)
            {
                RectTransform art = archiveStatusText.rectTransform;
                art.anchoredPosition = new Vector2(20f, -54f);
                art.sizeDelta = new Vector2(396f, 26f);
                archiveStatusText.fontSize = 13;
                archiveStatusText.alignment = TextAnchor.MiddleLeft;
                archiveStatusText.resizeTextForBestFit = true;
                archiveStatusText.resizeTextMinSize = 10;
                archiveStatusText.resizeTextMaxSize = 13;
                archiveStatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
                archiveStatusText.verticalOverflow = VerticalWrapMode.Truncate;
            }

            if (reloadKeysButton != null)
            {
                RectTransform rrt = reloadKeysButton.GetComponent<RectTransform>();
                if (rrt != null)
                {
                    rrt.anchoredPosition = new Vector2(20f, -96f);
                    rrt.sizeDelta = new Vector2(190f, 38f);
                }
            }

            if (restartButton != null)
            {
                RectTransform brt = restartButton.GetComponent<RectTransform>();
                if (brt != null)
                {
                    brt.anchoredPosition = new Vector2(226f, -96f);
                    brt.sizeDelta = new Vector2(190f, 38f);
                }
            }

            if (toastRoot != null)
            {
                RectTransform trt = toastRoot.GetComponent<RectTransform>();
                if (trt != null)
                {
                    trt.anchoredPosition = new Vector2(-32f, -18f);
                    trt.sizeDelta = new Vector2(560f, 48f);
                }
            }

            if (toastText != null)
            {
                RectTransform txtRt = toastText.rectTransform;
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(26f, 6f);
                txtRt.offsetMax = new Vector2(-26f, -6f);
                toastText.fontSize = 17;
                toastText.alignment = TextAnchor.MiddleCenter;
                toastText.resizeTextForBestFit = true;
                toastText.resizeTextMinSize = 12;
                toastText.resizeTextMaxSize = 17;
                toastText.horizontalOverflow = HorizontalWrapMode.Wrap;
                toastText.verticalOverflow = VerticalWrapMode.Truncate;
            }
        }

        private static string ShortenMiddle(string text, int maxLen)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLen) return text ?? "";
            int head = Mathf.Max(6, (maxLen - 3) * 2 / 3);
            int tail = Mathf.Max(4, maxLen - 3 - head);
            return text.Substring(0, head) + "..." + text.Substring(text.Length - tail);
        }

        private static string FormatCompactArchiveLabel(string nickname, string relativePath)
        {
            string fileName = string.IsNullOrEmpty(relativePath)
                ? "rehab_archive.json"
                : System.IO.Path.GetFileName(relativePath.Replace('\\', '/'));
            string shortFile = ShortenMiddle(fileName, 28);
            return $"档案[{nickname}]：{shortFile}";
        }

        private void SyncActiveProfileVisuals()
        {
            RehabDataManager dm = RehabDataManager.Instance;
            string name = dm != null ? dm.ActiveNickname : "小奥";

            if (profileManagerButtonText != null)
            {
                string shortName = name.Length > 4 ? name.Substring(0, 4) : name;
                profileManagerButtonText.text = $"◆ {shortName} · 档案";
            }
            if (playerController != null)
            {
                playerController.SetDisplayName(name);
            }
            if (archiveStatusText != null && dm != null)
            {
                archiveStatusText.text = dm.BackendStatusSummary;
            }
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
                        ? new Vector2(toggleOffsetX - 140f, -18f)
                        : new Vector2(toggleOffsetX, -60f);
                }
            }
            if (profileManagerButton != null)
            {
                RectTransform prt = profileManagerButton.GetComponent<RectTransform>();
                if (prt != null)
                {
                    prt.anchoredPosition = _statusCollapsed
                        ? new Vector2(toggleOffsetX - 280f, -18f)
                        : new Vector2(toggleOffsetX, -102f);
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
                if (IsProfileModalOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    OpenProfileModal(false);
                    return;
                }

                bool typing = fallbackInputField != null && fallbackInputField.isFocused;
                if (typing && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                {
                    SendFromInputField();
                }
                else if (!typing && !IsProfileModalOpen && kb.tabKey.wasPressedThisFrame)
                {
                    ToggleAllPanelsCollapsed();
                }
                else if (!typing && !IsProfileModalOpen && kb.mKey.wasPressedThisFrame)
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

            int total = taskManager.EnabledTaskCount;
            int doneCount = taskManager.CompletedEnabledTaskCount;
            _targetProgressFill = Mathf.Clamp01((float)doneCount / total);

            if (taskCountBadgeText != null)
            {
                taskCountBadgeText.text = taskManager.AllTasksCompleted ? "★ 全部完成" : $"{doneCount} / {total}";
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

            string nextTask = null;
            void ShowTask(int index, bool completed, string title)
            {
                UpdateTaskRow(index, completed, title);
                if (nextTask == null && !completed && taskManager.IsTaskEnabled(FarmTaskManager.AllTaskCodes[index]))
                    nextTask = title;
            }

            ShowTask(0, taskManager.TaskGreetDone, "1. 按住 V 键向阿狸打招呼");
            ShowTask(1, taskManager.TaskSowPatchDone, sowText);
            ShowTask(2, taskManager.TaskBloomPatchDone, bloomText);
            ShowTask(3, taskManager.TaskPickDone, $"4. 采摘 {target} 个成熟红苹果  {pickedShown}/{target}{pickExtra}");
            ShowTask(4, taskManager.TaskDeliverDone, $"5. 把苹果放进阿狸身旁的果篮  {deliveredShown}/{target}{deliverExtra}");
            ShowTask(5, taskManager.TaskWindmillDone, "6. 按 E 让果园入口大风车加速转动");

            string sortText = taskManager.TaskSortProduceDone
                ? $"7. 东侧分类台：按颜色整理果蔬  {taskManager.targetSortCount}/{taskManager.targetSortCount}"
                : (taskManager.HasSortingProduce
                    ? $"7. 把「{taskManager.HeldSortingProduce.produceDisplayName}」放进对应颜色篮  {taskManager.SortedProduceCount}/{taskManager.targetSortCount}"
                    : $"7. 东侧分类台：按颜色整理果蔬  {taskManager.SortedProduceCount}/{taskManager.targetSortCount}");
            ShowTask(6, taskManager.TaskSortProduceDone, sortText);

            if (taskMiniExpandText != null && taskMiniExpandButton != null)
            {
                taskMiniExpandText.text = nextTask == null
                    ? "★ 任务完成 ▼"
                    : $"☀ {doneCount}/{total}   {nextTask}   ▼";
                float width = Mathf.Clamp(taskMiniExpandText.preferredWidth + 44f, 168f, 520f);
                taskMiniExpandButton.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 42f);
            }

            if (statsText != null)
            {
                string toolState;
                if (taskManager.HasSortingProduce)
                {
                    toolState = $"{taskManager.HeldSortingProduce.produceDisplayName}（待分类）";
                }
                else if (taskManager.HasWateringCan)
                {
                    toolState = taskManager.HasSeedBag ? "种子袋+水壶" : "小水壶";
                }
                else
                {
                    toolState = taskManager.HasSeedBag ? "花种子袋" : "空手";
                }
                statsText.text = $"手持：{toolState}   ·   背包红苹果：{taskManager.ApplesInBag} 个   ·   求助：{taskManager.TotalHelpCount} 次\nWASD 移动   ·   E 互动/分类   ·   按住 V 跟阿狸说话";
            }
        }

        private void UpdateTaskRow(int index, bool completed, string title)
        {
            if (index < 0 || index >= FarmTaskManager.TotalTaskCount) return;
            bool visible = taskManager.IsTaskEnabled(FarmTaskManager.AllTaskCodes[index]);
            if (index < taskRowBgs.Length && taskRowBgs[index] != null)
            {
                taskRowBgs[index].gameObject.SetActive(visible);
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
            string cleanMsg = string.IsNullOrEmpty(message) ? "" : message.Replace("\n", " ");
            // 使用不换行空格避免 ★ 单独留在首行，同时按长度动态适配胶囊尺寸且不碰左右侧面板
            toastText.text = "★\u00A0" + cleanMsg;

            RectTransform trt = toastRoot.GetComponent<RectTransform>();
            if (trt != null)
            {
                float estWidth = Mathf.Clamp(cleanMsg.Length * 18f + 92f, 340f, 600f);
                float estHeight = cleanMsg.Length > 32 ? 58f : 48f;
                trt.anchoredPosition = new Vector2(-32f, -18f);
                trt.sizeDelta = new Vector2(estWidth, estHeight);
            }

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

        private void BackendChanged(bool online, string summary) => SyncActiveProfileVisuals();

        private void HandleDataSaved(string path)
        {
            if (archiveStatusText != null)
            {
                RehabDataManager dm = RehabDataManager.Instance;
                if (dm != null)
                {
                    archiveStatusText.text = dm.BackendStatusSummary;
                }
                else
                {
                    archiveStatusText.text = "档案已同步：rehab_archive.json";
                }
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
            bool isPlayer = speaker != "阿狸";
            ApplySpeakerAvatarVisual(isPlayer);
            _avatarPopTimer = 0.30f;
            if (dialogueSpeakerText != null)
            {
                dialogueSpeakerText.text = isPlayer ? $"{speaker}（你说）" : "阿狸（AI 陪伴伙伴）";
                dialogueSpeakerText.color = isPlayer ? _xiaoAoColor : _aliColor;
            }
            if (dialogueBodyText != null)
            {
                dialogueBodyText.text = content;
            }

            string brief = content ?? "";
            if (brief.Length > 22) brief = brief.Substring(0, 22) + "…";
            _lastShortDialogue = $"{speaker}：{brief}  ▲";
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

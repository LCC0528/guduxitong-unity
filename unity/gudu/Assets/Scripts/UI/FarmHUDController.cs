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
    /// 农场康复端 HUD 控制器：任务列表、互动提示胶囊、阿狸字幕框、录音状态与快捷求助/文字输入兜底。
    /// </summary>
    public class FarmHUDController : MonoBehaviour
    {
        public PlayerController playerController;
        public FarmTaskManager taskManager;
        public VoiceChatController voiceChatController;

        [Header("Top-Left Task Panel")]
        public Text taskChecklistText;
        public Text statsText;

        [Header("Top-Right Status Panel")]
        public Text keyStatusText;
        public Text archiveStatusText;
        public Button reloadKeysButton;
        public Button restartButton;

        [Header("Center Floating Prompt & Toast")]
        public GameObject interactPromptRoot;
        public Text interactPromptText;
        public GameObject toastRoot;
        public Text toastText;

        [Header("Bottom Chat Panel")]
        public Text dialogueSpeakerText;
        public Text dialogueBodyText;
        public Image voiceIndicatorBg;
        public Text voiceStatusText;
        public InputField fallbackInputField;
        public Button sendTextButton;
        public Button quickGreetButton;
        public Button quickWhatToDoButton;
        public Button quickWhereAppleButton;

        private float _toastHideAt;
        private readonly Color _idleVoiceColor = new Color(0.18f, 0.36f, 0.29f, 0.92f);
        private readonly Color _recordingVoiceColor = new Color(0.84f, 0.31f, 0.24f, 0.96f);

        private void Awake()
        {
            ChineseFontHelper.ApplyToHierarchy(transform);
        }

        private void Start()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
            if (taskManager == null) taskManager = FindFirstObjectByType<FarmTaskManager>();
            if (voiceChatController == null) voiceChatController = FindFirstObjectByType<VoiceChatController>();

            if (playerController != null)
            {
                playerController.OnInteractPromptChanged += HandleInteractPromptChanged;
            }
            if (taskManager != null)
            {
                taskManager.OnTaskStateChanged += RefreshTaskPanel;
                taskManager.OnSystemToast += ShowToast;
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

            if (interactPromptRoot != null) interactPromptRoot.SetActive(false);
            if (toastRoot != null) toastRoot.SetActive(false);

            RefreshTaskPanel();
        }

        private void Update()
        {
            if (toastRoot != null && toastRoot.activeSelf && Time.time >= _toastHideAt)
            {
                toastRoot.SetActive(false);
            }

            // 文字输入框聚焦时按 Enter 直接发送
            Keyboard kb = Keyboard.current;
            if (kb != null && fallbackInputField != null && fallbackInputField.isFocused &&
                (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                SendFromInputField();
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

            bool s1Done = taskManager.CurrentStage > FarmTaskStage.GreetAli;
            bool s2Done = taskManager.CurrentStage > FarmTaskStage.PickApples;
            bool s3Done = taskManager.CurrentStage == FarmTaskStage.AllCompleted;

            string line1 = $"{(s1Done ? "[已完成]" : "[进行中]")} 1. 按住 V 键向阿狸打招呼";
            string line2 = $"{(s2Done ? "[已完成]" : (s1Done ? "[进行中]" : "[待解锁]"))} 2. 采摘成熟红苹果 ({taskManager.TotalPickedApples}/{taskManager.targetAppleCount})";
            string line3 = $"{(s3Done ? "[已完成]" : (s2Done ? "[进行中]" : "[待解锁]"))} 3. 把苹果放进阿狸身旁的果篮 ({taskManager.ApplesDelivered}/{taskManager.targetAppleCount})";

            if (taskChecklistText != null)
            {
                taskChecklistText.text = $"{line1}\n{line2}\n{line3}";
            }

            if (statsText != null)
            {
                statsText.text = $"背包红苹果：{taskManager.ApplesInBag} 个   |   向阿狸求助：{taskManager.TotalHelpCount} 次\n操作：WASD 移动  |  E 采摘/交付  |  按住 V 语音对话  |  滚轮缩放";
            }
        }

        private void HandleInteractPromptChanged(string prompt)
        {
            if (interactPromptRoot == null || interactPromptText == null) return;
            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            interactPromptRoot.SetActive(hasPrompt);
            if (hasPrompt)
            {
                interactPromptText.text = prompt;
            }
        }

        private void ShowToast(string message)
        {
            if (toastRoot == null || toastText == null) return;
            toastText.text = message;
            toastRoot.SetActive(true);
            _toastHideAt = Time.time + 4.5f;
        }

        private void HandleKeyStatusUpdated(string status)
        {
            if (keyStatusText != null)
            {
                keyStatusText.text = $"AI 状态：{status}";
            }
        }

        private void HandleDataSaved(string path)
        {
            if (archiveStatusText != null)
            {
                archiveStatusText.text = "康复档案：已自动同步至 database/rehab_archive.json";
            }
        }

        private void HandleVoiceStatusChanged(string status, bool recording)
        {
            if (voiceStatusText != null) voiceStatusText.text = status;
            if (voiceIndicatorBg != null) voiceIndicatorBg.color = recording ? _recordingVoiceColor : _idleVoiceColor;
        }

        private void HandleDialogueReceived(string speaker, string content)
        {
            if (dialogueSpeakerText != null)
            {
                dialogueSpeakerText.text = speaker == "小奥" ? "小奥（你说）：" : "阿狸回应：";
                dialogueSpeakerText.color = speaker == "小奥"
                    ? new Color(0.18f, 0.45f, 0.72f, 1f)
                    : new Color(0.84f, 0.36f, 0.16f, 1f);
            }
            if (dialogueBodyText != null)
            {
                dialogueBodyText.text = content;
            }
        }
    }
}

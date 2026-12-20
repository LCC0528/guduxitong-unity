using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using GuduRehab.Companion;
using GuduRehab.Config;
using GuduRehab.Data;
using GuduRehab.Farm;
using GuduRehab.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;

namespace GuduRehab.AI
{
    [Serializable]
    internal class BaiduTokenResponse
    {
        public string access_token;
        public int expires_in;
        public string error;
        public string error_description;
    }

    [Serializable]
    internal class BaiduSttRequest
    {
        public string format = "wav";
        public int rate = 16000;
        public int channel = 1;
        public string cuid = "gudu_unity_xiaoao";
        public string token;
        public int dev_pid = 1537;
        public string speech;
        public int len;
    }

    [Serializable]
    internal class BaiduSttResponse
    {
        public int err_no;
        public string err_msg;
        public string[] result;
    }

    [Serializable]
    internal class DeepSeekMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    internal class DeepSeekRequest
    {
        public string model;
        public List<DeepSeekMessage> messages;
        public float temperature = 0.7f;
        public int max_tokens = 160;
    }

    [Serializable]
    internal class DeepSeekChoice
    {
        public DeepSeekMessage message;
    }

    [Serializable]
    internal class DeepSeekResponse
    {
        public List<DeepSeekChoice> choices;
    }

    /// <summary>
    /// 核心 AI 语音与对话编排控制器：
    /// 按住 V 录音 -> 百度云 STT -> DeepSeek（携带农场实时任务与方位上下文）-> 百度云 TTS 播报，
    /// 并支持文字输入与快捷求助兜底。
    /// </summary>
    public class VoiceChatController : MonoBehaviour
    {
        public string customSecretsPath = "";
        public int maxRecordSeconds = 15;
        public AliCompanion aliCompanion;

        public string KeyStatusSummary { get; private set; } = "初始化中...";
        public bool IsBusy { get; private set; }
        public bool IsRecording { get; private set; }

        public event Action<string> OnKeyStatusUpdated;
        public event Action<string, bool> OnVoiceStatusChanged;
        public event Action<string, string> OnDialogueReceived; // (speaker, content)

        private SecretsConfig _secrets;
        private string _baiduToken;
        private float _baiduTokenExpireAt;
        private string _micDevice;
        private AudioClip _recordingClip;
        private float _recordStartTime;
        private Coroutine _ambientSpeechRoutine;
        private Coroutine _ambientBubbleResetRoutine;
        private readonly List<DeepSeekMessage> _history = new List<DeepSeekMessage>();

        private static string ActivePlayerName =>
            RehabDataManager.Instance != null ? RehabDataManager.Instance.ActiveNickname : "小奥";

        private void Start()
        {
            ReloadSecrets();

            if (Microphone.devices.Length > 0)
            {
                _micDevice = Microphone.devices[0];
            }

            OnVoiceStatusChanged?.Invoke("按住 V 键跟阿狸语音说话（也可以在下方直接打字或点快捷求助）", false);
            OnDialogueReceived?.Invoke("阿狸", $"你好呀{ActivePlayerName}！欢迎来到阳光小农场～按住 V 键跟我打个招呼吧，不知道做什么时随时问我哦！");
        }

        /// <summary>
        /// 切换玩家个人档案时重置 AI 对话上下文与欢迎语，确保不同小朋友之间零记忆串档。
        /// </summary>
        public void ResetConversationForActiveProfile()
        {
            CancelRecording();
            StopAllCoroutines();
            _ambientSpeechRoutine = null;
            _ambientBubbleResetRoutine = null;
            IsBusy = false;
            _history.Clear();
            if (aliCompanion != null && aliCompanion.voiceAudioSource != null && aliCompanion.voiceAudioSource.isPlaying)
            {
                aliCompanion.voiceAudioSource.Stop();
                aliCompanion.SetSpeakingState(false);
            }
            string name = ActivePlayerName;
            OnVoiceStatusChanged?.Invoke($"已切换至「{name}」个人档案 · 按住 V 键跟阿狸说话", false);
            OnDialogueReceived?.Invoke("阿狸", $"你好呀{name}！欢迎来到阳光小农场～这是你的专属档案，按住 V 键跟我打个招呼吧！");
        }

        public void ReloadSecrets()
        {
            _secrets = SecretsLoader.Load(customSecretsPath, out string resolvedPath, out string msg);
            KeyStatusSummary = msg;
            _baiduToken = null;
            _baiduTokenExpireAt = 0f;
            Debug.Log($"[VoiceChatController] 密钥路径: {resolvedPath} | 状态: {msg}");
            OnKeyStatusUpdated?.Invoke(KeyStatusSummary);
        }

        private void Update()
        {
            if (PlayerController.IsTypingInUI())
            {
                if (IsRecording)
                {
                    CancelRecording();
                }
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (!IsBusy && !IsRecording && kb.vKey.wasPressedThisFrame)
            {
                BeginVoiceRecording();
            }
            else if (IsRecording)
            {
                float elapsed = Time.time - _recordStartTime;
                OnVoiceStatusChanged?.Invoke($"正在倾听{ActivePlayerName}说话...（{elapsed:F1}s）松开 V 发送给阿狸", true);

                if (kb.vKey.wasReleasedThisFrame || elapsed >= maxRecordSeconds - 0.2f)
                {
                    EndVoiceRecordingAndProcess();
                }
            }
        }

        private void BeginVoiceRecording()
        {
            StopAmbientSpeech();
            if (aliCompanion != null && aliCompanion.voiceAudioSource != null && aliCompanion.voiceAudioSource.isPlaying)
            {
                aliCompanion.voiceAudioSource.Stop();
                aliCompanion.SetSpeakingState(false);
            }
            if (Microphone.devices.Length == 0)
            {
                OnVoiceStatusChanged?.Invoke("未检测到麦克风设备，请使用下方文字输入或快捷求助按钮～", false);
                return;
            }

            _micDevice = Microphone.devices[0];
            _recordingClip = Microphone.Start(_micDevice, false, maxRecordSeconds, 16000);
            _recordStartTime = Time.time;
            IsRecording = true;

            aliCompanion?.SetStatusBubble($"正在听{ActivePlayerName}说...");
            OnVoiceStatusChanged?.Invoke($"正在倾听{ActivePlayerName}说话... 松开 V 发送", true);
        }

        private void CancelRecording()
        {
            if (!IsRecording) return;
            IsRecording = false;
            if (!string.IsNullOrEmpty(_micDevice) && Microphone.IsRecording(_micDevice))
            {
                Microphone.End(_micDevice);
            }
            aliCompanion?.SetStatusBubble("阿狸（按住 V 跟我说话）");
            OnVoiceStatusChanged?.Invoke("按住 V 键跟阿狸语音说话", false);
        }

        private void EndVoiceRecordingAndProcess()
        {
            if (!IsRecording) return;
            IsRecording = false;

            int recordedPos = 0;
            if (!string.IsNullOrEmpty(_micDevice))
            {
                recordedPos = Microphone.GetPosition(_micDevice);
                Microphone.End(_micDevice);
            }

            float duration = Time.time - _recordStartTime;
            if (duration < 0.25f || _recordingClip == null)
            {
                aliCompanion?.SetStatusBubble("阿狸（按住 V 跟我说话）");
                OnVoiceStatusChanged?.Invoke("说话时间太短啦，请按住 V 键稍微多说一会儿再松开～", false);
                return;
            }

            if (recordedPos <= 0)
            {
                recordedPos = Mathf.Clamp(Mathf.RoundToInt(duration * _recordingClip.frequency), 1, _recordingClip.samples);
            }

            byte[] wavBytes = WavUtility.EncodeTo16kMonoWav(_recordingClip, recordedPos);
            StartCoroutine(ProcessVoicePipelineCoroutine(wavBytes));
        }

        /// <summary>
        /// 文字输入框或快捷按钮发送消息（与语音共用同一套 DeepSeek + 百度 TTS 链路）。
        /// </summary>
        public void SendTextMessage(string userText, string inputMode = "text")
        {
            if (IsBusy || string.IsNullOrWhiteSpace(userText)) return;
            StopAmbientSpeech();
            StartCoroutine(ProcessTextPipelineCoroutine(userText.Trim(), inputMode));
        }

        /// <summary>
        /// 由场景彩蛋科普、果蔬分类温和颜色提示或蝴蝶环绕问候触发：
        /// 以不阻塞主对话（不占用 IsBusy）的方式让阿狸顺口说一句温暖小话，并在空闲且已配置百度语音时轻声朗读。
        /// </summary>
        public void PresentAliAmbientLine(string aliText, bool playTtsIfReady = true, string inputMode = "ambient_curio")
        {
            if (string.IsNullOrWhiteSpace(aliText)) return;
            string clean = aliText.Trim();

            OnDialogueReceived?.Invoke("阿狸", clean);
            FarmTaskManager taskMgr = FarmTaskManager.Instance;
            RehabDataManager.Instance?.RecordDialogue(RehabDataManager.Instance.ActiveProfile?.companion_name ?? "阿狸", clean, inputMode, taskMgr != null ? taskMgr.GetCurrentTaskShortTitle() : "");

            if (aliCompanion != null)
            {
                aliCompanion.PlayHappyHop();
                if (!aliCompanion.IsGuiding && !IsRecording && !IsBusy)
                {
                    string shortBubble = clean.Length > 13 ? clean.Substring(0, 12) + "…" : clean;
                    aliCompanion.SetStatusBubble(shortBubble);
                    if (_ambientBubbleResetRoutine != null) StopCoroutine(_ambientBubbleResetRoutine);
                    _ambientBubbleResetRoutine = StartCoroutine(RestoreAliBubbleAfterDelay(4.6f));
                }
            }

            if (playTtsIfReady && !IsBusy && !IsRecording)
            {
                bool hasBaidu = _secrets != null &&
                                SecretsLoader.IsKeyFilled(_secrets.baidu_cloud.api_key) &&
                                SecretsLoader.IsKeyFilled(_secrets.baidu_cloud.secret_key);
                if (hasBaidu)
                {
                    StopAmbientSpeech();
                    _ambientSpeechRoutine = StartCoroutine(PlayAmbientTtsCoroutine(clean));
                }
            }
        }

        private void StopAmbientSpeech()
        {
            if (_ambientSpeechRoutine != null)
            {
                StopCoroutine(_ambientSpeechRoutine);
                _ambientSpeechRoutine = null;
            }
            if (_ambientBubbleResetRoutine != null)
            {
                StopCoroutine(_ambientBubbleResetRoutine);
                _ambientBubbleResetRoutine = null;
            }
        }

        private IEnumerator RestoreAliBubbleAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (!IsBusy && !IsRecording && aliCompanion != null && !aliCompanion.IsGuiding)
            {
                aliCompanion.SetStatusBubble("阿狸（按住 V 跟我说话）");
            }
            _ambientBubbleResetRoutine = null;
        }

        private IEnumerator PlayAmbientTtsCoroutine(string text)
        {
            string tokenErr = null;
            yield return EnsureBaiduTokenCoroutine(err => tokenErr = err);
            if (!string.IsNullOrEmpty(tokenErr) || IsBusy || IsRecording)
            {
                _ambientSpeechRoutine = null;
                yield break;
            }
            yield return CallBaiduTtsAndPlayCoroutine(text);
            _ambientSpeechRoutine = null;
        }

        private IEnumerator ProcessVoicePipelineCoroutine(byte[] wavBytes)
        {
            IsBusy = true;
            aliCompanion?.SetStatusBubble("阿狸正在听懂你的话...");
            OnVoiceStatusChanged?.Invoke("正在将语音转为文字（百度云 STT）...", false);

            bool hasBaidu = _secrets != null &&
                            SecretsLoader.IsKeyFilled(_secrets.baidu_cloud.api_key) &&
                            SecretsLoader.IsKeyFilled(_secrets.baidu_cloud.secret_key);

            if (!hasBaidu)
            {
                IsBusy = false;
                aliCompanion?.SetStatusBubble("请填写百度语音密钥或用文字提问");
                OnVoiceStatusChanged?.Invoke("未填写百度云密钥，语音转文字已跳过；请填入 secrets.json 或直接用下方文字/快捷按钮体验！", false);
                yield break;
            }

            string tokenErr = null;
            yield return EnsureBaiduTokenCoroutine(err => tokenErr = err);
            if (!string.IsNullOrEmpty(tokenErr))
            {
                IsBusy = false;
                aliCompanion?.SetStatusBubble("百度语音鉴权失败");
                OnVoiceStatusChanged?.Invoke($"百度语音鉴权失败：{tokenErr}", false);
                yield break;
            }

            string recognizedText = null;
            string sttErr = null;
            yield return CallBaiduSttCoroutine(wavBytes, (text, err) =>
            {
                recognizedText = text;
                sttErr = err;
            });

            if (!string.IsNullOrEmpty(sttErr) || string.IsNullOrWhiteSpace(recognizedText))
            {
                IsBusy = false;
                aliCompanion?.SetStatusBubble("没听清，可以再说一次哦");
                OnVoiceStatusChanged?.Invoke($"语音识别提示：{sttErr ?? "没有听清声音，请靠近麦克风重试或使用文字输入"}", false);
                yield break;
            }

            yield return RunLlmAndTtsCoroutine(recognizedText, "voice");
            IsBusy = false;
        }

        private IEnumerator ProcessTextPipelineCoroutine(string userText, string inputMode)
        {
            IsBusy = true;
            yield return RunLlmAndTtsCoroutine(userText, inputMode);
            IsBusy = false;
        }

        private IEnumerator RunLlmAndTtsCoroutine(string userText, string inputMode)
        {
            FarmTaskManager taskMgr = FarmTaskManager.Instance;
            bool firstGreet = taskMgr != null && !taskMgr.TaskGreetDone;
            string liveContext = taskMgr != null ? taskMgr.GetLiveContextForAI() : "当前在阳光小农场。";

            string playerName = ActivePlayerName;
            OnDialogueReceived?.Invoke(playerName, userText);
            RehabDataManager.Instance?.RecordDialogue(playerName, userText, inputMode, taskMgr != null ? taskMgr.GetCurrentTaskShortTitle() : "");

            if (firstGreet)
            {
                taskMgr.NotifyGreetedAli();
                liveContext = taskMgr.GetLiveContextForAI() +
                    (taskMgr.AllTasksCompleted
                        ? $"\n特别说明：{playerName}刚刚向阿狸打了招呼，且所有农场任务已全部完成！请热情夸奖{playerName}今天非常棒。"
                        : $"\n特别说明：{playerName}刚刚完成了向阿狸打招呼，请先热情回应他，再根据上方未完成的任务温柔提示下一步做什么。");
            }
            else
            {
                taskMgr?.NotifyPlayerAskedHelp();
            }

            // 提前解析玩家口语中的寻路/带路意图（如“在哪里拿水壶”“种子袋在哪”“带我去摘苹果”）
            GuideTargetKind localGuideKind = GuideTargetKind.None;
            if (taskMgr != null)
            {
                taskMgr.TryParseGuideIntent(userText, out localGuideKind);
            }

            if (localGuideKind != GuideTargetKind.None)
            {
                liveContext += $"\n特别说明：{playerName}正在询问某个交互点的位置或请求你带路！请温柔回答具体位置，并加上一句“跟着我走，我带你过去！”，并在回复末尾附带对应的领路指令标签（仅此一项，如 [GUIDE:watering_can] / [GUIDE:seed_bag] / [GUIDE:flower_patch] / [GUIDE:apple] / [GUIDE:basket] / [GUIDE:windmill] / [GUIDE:sorting_station] / [GUIDE:next]）。";
            }

            aliCompanion?.SetStatusBubble("阿狸思考中...");
            OnVoiceStatusChanged?.Invoke("阿狸正在思考怎么回答你（DeepSeek）...", false);

            string replyText = null;
            string llmErr = null;
            bool hasDeepSeek = _secrets != null && SecretsLoader.IsKeyFilled(_secrets.deepseek.api_key);

            if (hasDeepSeek)
            {
                yield return CallDeepSeekCoroutine(userText, liveContext, (reply, err) =>
                {
                    replyText = reply;
                    llmErr = err;
                });
            }

            if (string.IsNullOrWhiteSpace(replyText))
            {
                string fallback = taskMgr != null
                    ? taskMgr.GetOfflineContextHint(userText)
                    : $"{playerName}别着急，阿狸一直陪着你呢！我们可以去前面果树下摘红苹果哦～";

                if (!hasDeepSeek)
                {
                    replyText = fallback;
                    OnVoiceStatusChanged?.Invoke("离线情境引导模式（在 secrets.json 填入密钥即可开启 DeepSeek + 百度语音）", false);
                }
                else
                {
                    replyText = fallback;
                    Debug.LogWarning($"[VoiceChatController] DeepSeek 调用异常，已切换情境兜底: {llmErr}");
                    OnVoiceStatusChanged?.Invoke($"DeepSeek 网络波动，已启用本地引导：{llmErr}", false);
                }
            }

            // 提取并清洗 DeepSeek 返回的 [GUIDE:xxx] 标签，避免出现在对话卡或被 TTS 读出
            GuideTargetKind llmGuideKind = ExtractAndStripGuideTag(ref replyText);
            GuideTargetKind finalGuideKind = llmGuideKind != GuideTargetKind.None ? llmGuideKind : localGuideKind;

            // 记录历史对话（最多保留最近 6 条）
            _history.Add(new DeepSeekMessage { role = "user", content = userText });
            _history.Add(new DeepSeekMessage { role = "assistant", content = replyText });
            while (_history.Count > 6)
            {
                _history.RemoveAt(0);
            }

            OnDialogueReceived?.Invoke("阿狸", replyText);
            RehabDataManager.Instance?.RecordDialogue(RehabDataManager.Instance.ActiveProfile?.companion_name ?? "阿狸", replyText, inputMode, taskMgr != null ? taskMgr.GetCurrentTaskShortTitle() : "");

            // 若识别到寻路/带路意图，立即让小狸出发带路前往目标；若只是口头提示某物体，也同步点亮该物体提示特效
            bool startedGuiding = false;
            if (taskMgr != null && finalGuideKind != GuideTargetKind.None)
            {
                startedGuiding = taskMgr.TryStartAliGuide(finalGuideKind, out _);
            }
            if (!startedGuiding && taskMgr != null)
            {
                taskMgr.TriggerHintFromAliReply(replyText, finalGuideKind);
            }
            if (!startedGuiding)
            {
                aliCompanion?.SetStatusBubble("阿狸回应中...");
            }

            // 尝试百度 TTS 播放语音
            bool hasBaidu = _secrets != null &&
                            SecretsLoader.IsKeyFilled(_secrets.baidu_cloud.api_key) &&
                            SecretsLoader.IsKeyFilled(_secrets.baidu_cloud.secret_key);

            if (hasBaidu)
            {
                string tokenErr = null;
                yield return EnsureBaiduTokenCoroutine(err => tokenErr = err);
                if (string.IsNullOrEmpty(tokenErr))
                {
                    OnVoiceStatusChanged?.Invoke("阿狸正在开口说话（百度云 TTS）...", false);
                    yield return CallBaiduTtsAndPlayCoroutine(replyText);
                }
                else
                {
                    OnVoiceStatusChanged?.Invoke($"阿狸已文字回复（语音播报鉴权失败：{tokenErr}）", false);
                }
            }
            else
            {
                if (!startedGuiding) aliCompanion?.PlayHappyHop();
                yield return new WaitForSeconds(0.6f);
            }

            aliCompanion?.SetSpeakingState(false);
            if (aliCompanion == null || !aliCompanion.IsGuiding)
            {
                aliCompanion?.SetStatusBubble("阿狸（按住 V 跟我说话）");
            }
            OnVoiceStatusChanged?.Invoke(
                aliCompanion != null && aliCompanion.IsGuiding
                    ? $"小狸正在带路前往「{aliCompanion.CurrentGuideTargetLabel}」，快跟上小狸吧！"
                    : "按住 V 键跟阿狸语音说话（不知道在哪或怎么走随时问我，我会带你过去哦）",
                false);
        }

        private static GuideTargetKind ExtractAndStripGuideTag(ref string replyText)
        {
            if (string.IsNullOrEmpty(replyText)) return GuideTargetKind.None;

            Match match = Regex.Match(replyText, @"\[GUIDE\s*:\s*([a-zA-Z0-9_]+)\]", RegexOptions.IgnoreCase);
            GuideTargetKind parsed = GuideTargetKind.None;
            if (match.Success)
            {
                parsed = FarmTaskManager.ParseGuideTagName(match.Groups[1].Value);
                replyText = Regex.Replace(replyText, @"\s*\[GUIDE\s*:\s*[a-zA-Z0-9_]+\]\s*", "", RegexOptions.IgnoreCase).Trim();
            }
            return parsed;
        }

        private IEnumerator EnsureBaiduTokenCoroutine(Action<string> onError)
        {
            if (!string.IsNullOrEmpty(_baiduToken) && Time.realtimeSinceStartup < _baiduTokenExpireAt)
            {
                yield break;
            }

            string url = "https://aip.baidubce.com/oauth/2.0/token" +
                         "?grant_type=client_credentials" +
                         "&client_id=" + UnityWebRequest.EscapeURL(_secrets.baidu_cloud.api_key.Trim()) +
                         "&client_secret=" + UnityWebRequest.EscapeURL(_secrets.baidu_cloud.secret_key.Trim());

            using (UnityWebRequest req = UnityWebRequest.PostWwwForm(url, ""))
            {
                req.timeout = 15;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    onError?.Invoke(req.error);
                    yield break;
                }

                BaiduTokenResponse resp = JsonUtility.FromJson<BaiduTokenResponse>(req.downloadHandler.text);
                if (resp == null || string.IsNullOrEmpty(resp.access_token))
                {
                    onError?.Invoke(resp != null && !string.IsNullOrEmpty(resp.error_description)
                        ? resp.error_description
                        : "未返回 access_token");
                    yield break;
                }

                _baiduToken = resp.access_token;
                _baiduTokenExpireAt = Time.realtimeSinceStartup + Mathf.Max(300, resp.expires_in - 300);
            }
        }

        private IEnumerator CallBaiduSttCoroutine(byte[] wavBytes, Action<string, string> callback)
        {
            int primaryPid = _secrets.baidu_cloud.dev_pid > 0 ? _secrets.baidu_cloud.dev_pid : 1537;
            string primaryUrl = primaryPid == 80001
                ? "https://vop.baidu.com/pro_api"
                : "https://vop.baidu.com/server_api";

            string text = null;
            int errNo = 0;
            string errMsg = null;

            yield return SendBaiduSttRequestCoroutine(primaryUrl, primaryPid, wavBytes, (t, code, msg) =>
            {
                text = t;
                errNo = code;
                errMsg = msg;
            });

            // 若标准版返回 3302（无权限），自动尝试极速版（pro_api / 80001）兜底
            if (errNo == 3302 && primaryPid != 80001)
            {
                yield return SendBaiduSttRequestCoroutine("https://vop.baidu.com/pro_api", 80001, wavBytes, (t, code, msg) =>
                {
                    if (code == 0 || code != 3302)
                    {
                        text = t;
                        errNo = code;
                        errMsg = msg;
                    }
                });
            }

            if (errNo == 0 && string.IsNullOrEmpty(errMsg))
            {
                callback?.Invoke(text, null);
            }
            else if (errNo == 3302)
            {
                callback?.Invoke(null, "错误码 3302（当前 Key 对应的百度应用未授权短语音识别，请在百度「应用列表」勾选语音识别或新建应用替换密钥后点「重载密钥」）");
            }
            else
            {
                callback?.Invoke(null, errMsg);
            }
        }

        private IEnumerator SendBaiduSttRequestCoroutine(string url, int devPid, byte[] wavBytes, Action<string, int, string> callback)
        {
            BaiduSttRequest payload = new BaiduSttRequest
            {
                token = _baiduToken,
                dev_pid = devPid,
                speech = Convert.ToBase64String(wavBytes),
                len = wavBytes.Length
            };

            string json = JsonUtility.ToJson(payload);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

            using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 20;

                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    callback?.Invoke(null, -1, req.error);
                    yield break;
                }

                BaiduSttResponse resp = JsonUtility.FromJson<BaiduSttResponse>(req.downloadHandler.text);
                if (resp == null)
                {
                    callback?.Invoke(null, -1, "STT 返回数据无法解析");
                    yield break;
                }

                if (resp.err_no != 0)
                {
                    callback?.Invoke(null, resp.err_no, $"错误码 {resp.err_no}: {resp.err_msg}");
                    yield break;
                }

                string text = (resp.result != null && resp.result.Length > 0) ? resp.result[0] : "";
                callback?.Invoke(text, 0, null);
            }
        }

        private IEnumerator CallDeepSeekCoroutine(string userText, string liveContext, Action<string, string> callback)
        {
            string baseUrl = string.IsNullOrWhiteSpace(_secrets.deepseek.base_url)
                ? "https://api.deepseek.com"
                : _secrets.deepseek.base_url.Trim().TrimEnd('/');
            string model = string.IsNullOrWhiteSpace(_secrets.deepseek.model)
                ? "deepseek-chat"
                : _secrets.deepseek.model.Trim();

            string playerName = ActivePlayerName;
            string systemPrompt =
                $"你是3D阳光农场里唯一的AI陪伴小伙伴「阿狸」（小朋友有时也叫你小狸），正在陪伴小朋友「{playerName}」进行轻松的孤独症社会适应与生活技能小游戏。\n" +
                $"你拥有真实的 3D 行动能力，可以亲自在农场里小跑带路把{playerName}领到任何交互点！\n" +
                "说话要求：\n" +
                "1. 语气非常温柔、耐心、鼓励式，绝不催促或责备；\n" +
                "2. 回复简短清晰（1~2句话，不超过55个汉字），不要用Markdown符号或表情符号（方便语音合成朗读）；\n" +
                $"3. 如果{playerName}问水壶/种子袋/花田/苹果/果篮/风车/果蔬分类台在哪里、怎么走、不知道做什么或让你带路，请根据下方【实时农场状态】告诉他方位并说“跟着我走，我带你过去！”，同时务必在回复最后加上对应的隐藏指令标签之一（系统会自动驱动你 3D 走过去并隐藏该标签）：\n" +
                "   - 带去拿小水壶：[GUIDE:watering_can]\n" +
                "   - 带去拿花种子袋：[GUIDE:seed_bag]\n" +
                "   - 带去右侧花田：[GUIDE:flower_patch]\n" +
                "   - 带去摘红苹果：[GUIDE:apple]\n" +
                "   - 带去收获果篮：[GUIDE:basket]\n" +
                "   - 带去果园大风车：[GUIDE:windmill]\n" +
                "   - 带去东侧果蔬颜色分类台：[GUIDE:sorting_station]\n" +
                "   - 带去当前下一步任务：[GUIDE:next]\n" +
                $"4. 若{playerName}只是普通打招呼或闲聊，不要加 [GUIDE:...] 标签。\n\n" +
                "【实时农场状态】\n" + liveContext;

            var rx = RehabDataManager.Instance?.ActivePrescription;
            if (!string.IsNullOrWhiteSpace(rx?.child_profile?.companion_name))
                systemPrompt = systemPrompt.Replace("「阿狸」", "「" + rx.child_profile.companion_name + "」");
            if (!string.IsNullOrWhiteSpace(rx?.ai_guidance?.prompt_addon))
                systemPrompt += "\n【康复师个性化引导处方】\n" + rx.ai_guidance.prompt_addon;

            List<DeepSeekMessage> msgs = new List<DeepSeekMessage>
            {
                new DeepSeekMessage { role = "system", content = systemPrompt }
            };
            msgs.AddRange(_history);
            msgs.Add(new DeepSeekMessage { role = "user", content = userText });

            DeepSeekRequest payload = new DeepSeekRequest
            {
                model = model,
                messages = msgs,
                temperature = 0.7f,
                max_tokens = 150
            };

            string json = JsonUtility.ToJson(payload);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

            using (UnityWebRequest req = new UnityWebRequest($"{baseUrl}/v1/chat/completions", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Authorization", "Bearer " + _secrets.deepseek.api_key.Trim());
                req.timeout = 25;

                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    callback?.Invoke(null, $"{req.error} ({req.responseCode})");
                    yield break;
                }

                DeepSeekResponse resp = JsonUtility.FromJson<DeepSeekResponse>(req.downloadHandler.text);
                if (resp?.choices != null && resp.choices.Count > 0 && resp.choices[0].message != null)
                {
                    callback?.Invoke(resp.choices[0].message.content.Trim(), null);
                }
                else
                {
                    callback?.Invoke(null, "DeepSeek 返回为空");
                }
            }
        }

        private IEnumerator CallBaiduTtsAndPlayCoroutine(string text)
        {
            string cleanText = SanitizeForTts(text);
            if (string.IsNullOrEmpty(cleanText)) yield break;

            // 百度 TTS 规范：tex 参数需做一次 URL 编码，再由 WWWForm 编码提交（双编码安全处理标点/特殊符号）
            WWWForm form = new WWWForm();
            form.AddField("tex", UnityWebRequest.EscapeURL(cleanText));
            form.AddField("tok", _baiduToken);
            form.AddField("cuid", "gudu_unity_ali");
            form.AddField("ctp", 1);
            form.AddField("lan", "zh");
            int speed = RehabDataManager.Instance?.ActivePrescription?.ai_guidance?.speech_pace switch
            {
                "slow" => 3, "lively" => 6,
                _ => _secrets.baidu_cloud.tts_spd > 0 ? _secrets.baidu_cloud.tts_spd : 4
            };
            form.AddField("spd", speed);
            form.AddField("pit", _secrets.baidu_cloud.tts_pit > 0 ? _secrets.baidu_cloud.tts_pit : 5);
            form.AddField("vol", _secrets.baidu_cloud.tts_vol > 0 ? _secrets.baidu_cloud.tts_vol : 7);
            form.AddField("per", _secrets.baidu_cloud.tts_per >= 0 ? _secrets.baidu_cloud.tts_per : 4);
            form.AddField("aue", 6); // aue=6 -> 16kHz PCM WAV，纯 C# 稳定解析

            using (UnityWebRequest req = UnityWebRequest.Post("https://tsn.baidu.com/text2audio", form))
            {
                req.timeout = 25;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[VoiceChatController] 百度 TTS 请求失败: {req.error}");
                    yield break;
                }

                string contentType = req.GetResponseHeader("Content-Type") ?? "";
                if (!contentType.ToLowerInvariant().Contains("audio"))
                {
                    Debug.LogWarning($"[VoiceChatController] 百度 TTS 返回非音频: {req.downloadHandler.text}");
                    yield break;
                }

                AudioClip clip = WavUtility.ToAudioClip(req.downloadHandler.data, "AliReply");
                if (clip != null && aliCompanion != null && aliCompanion.voiceAudioSource != null)
                {
                    aliCompanion.SetSpeakingState(true);
                    aliCompanion.voiceAudioSource.Stop();
                    aliCompanion.voiceAudioSource.clip = clip;
                    aliCompanion.voiceAudioSource.Play();

                    float wait = clip.length + 0.1f;
                    while (wait > 0f && aliCompanion.voiceAudioSource.isPlaying)
                    {
                        wait -= Time.deltaTime;
                        yield return null;
                    }
                    aliCompanion.SetSpeakingState(false);
                }
            }
        }

        private static string SanitizeForTts(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string noMd = Regex.Replace(input, @"[*_#`~\[\]()]", "");
            noMd = noMd.Replace("\r", " ").Replace("\n", " ").Trim();
            if (noMd.Length > 180) noMd = noMd.Substring(0, 180);
            return noMd;
        }
    }
}

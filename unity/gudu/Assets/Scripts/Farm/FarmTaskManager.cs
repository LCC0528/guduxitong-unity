using System;
using System.Text;
using GuduRehab.AI;
using GuduRehab.Companion;
using GuduRehab.Data;
using UnityEngine;

namespace GuduRehab.Farm
{
    public enum FarmTaskStage
    {
        GreetAli = 0,
        PickApples = 1,
        DeliverToBasket = 2,
        AllCompleted = 3
    }

    /// <summary>
    /// 农场三步结构化康复任务管理器，同时为 DeepSeek 提供实时场景与空间方位上下文。
    /// </summary>
    public class FarmTaskManager : MonoBehaviour
    {
        public static FarmTaskManager Instance { get; private set; }

        public int targetAppleCount = 3;
        public Transform playerTransform;
        public AliCompanion aliCompanion;
        public FruitBasket fruitBasket;
        public AudioSource sfxAudioSource;

        public FarmTaskStage CurrentStage { get; private set; } = FarmTaskStage.GreetAli;
        public int ApplesInBag { get; private set; }
        public int ApplesDelivered { get; private set; }
        public int TotalPickedApples => ApplesInBag + ApplesDelivered;
        public int CurrentStageHelpCount { get; private set; }
        public int TotalHelpCount { get; private set; }

        public event Action OnTaskStateChanged;
        public event Action<string> OnSystemToast;

        private float _stageStartTime;
        private int _stageInteractions;
        private AudioClip _pickClip;
        private AudioClip _successClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _stageStartTime = Time.time;
            _pickClip = WavUtility.CreateChimeClip(660f, 880f, 0.16f);
            _successClip = WavUtility.CreateChimeClip(523.25f, 1046.5f, 0.35f);
        }

        private void Start()
        {
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyPlayerAskedHelp()
        {
            CurrentStageHelpCount++;
            TotalHelpCount++;
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyGreetedAli()
        {
            if (CurrentStage != FarmTaskStage.GreetAli) return;

            _stageInteractions++;
            CompleteCurrentStage("greet_ali", "向小伙伴阿狸打招呼");

            if (TotalPickedApples >= targetAppleCount)
            {
                CurrentStage = FarmTaskStage.DeliverToBasket;
            }
            else
            {
                CurrentStage = FarmTaskStage.PickApples;
            }

            PlaySfx(_successClip);
            aliCompanion?.PlayHappyHop();
            OnSystemToast?.Invoke("任务 1 完成！接下来去果树下采摘 3 个红苹果吧～");
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyApplePicked()
        {
            ApplesInBag++;
            _stageInteractions++;
            PlaySfx(_pickClip);

            if (CurrentStage == FarmTaskStage.GreetAli && TotalPickedApples >= targetAppleCount)
            {
                OnSystemToast?.Invoke($"已摘到 {TotalPickedApples}/{targetAppleCount} 个红苹果！记得先按住 V 跟阿狸打个招呼哦～");
                OnTaskStateChanged?.Invoke();
                return;
            }

            if (CurrentStage == FarmTaskStage.PickApples)
            {
                if (TotalPickedApples >= targetAppleCount)
                {
                    CompleteCurrentStage("pick_apples", $"采摘 {targetAppleCount} 个成熟红苹果");
                    CurrentStage = FarmTaskStage.DeliverToBasket;
                    PlaySfx(_successClip);
                    aliCompanion?.PlayHappyHop();
                    OnSystemToast?.Invoke("太棒啦！红苹果摘够了，快去放到阿狸身旁的果篮里吧！");
                }
                else
                {
                    OnSystemToast?.Invoke($"采摘成功！当前已收集 {TotalPickedApples}/{targetAppleCount} 个红苹果。");
                }
            }
            else
            {
                OnSystemToast?.Invoke($"又摘到 1 个红苹果！（背包共 {ApplesInBag} 个）");
            }

            OnTaskStateChanged?.Invoke();
        }

        public int NotifyDeliverApplesToBasket()
        {
            if (ApplesInBag <= 0) return ApplesDelivered;

            ApplesDelivered += ApplesInBag;
            ApplesInBag = 0;
            _stageInteractions++;
            PlaySfx(_pickClip);

            if (CurrentStage == FarmTaskStage.DeliverToBasket && ApplesDelivered >= targetAppleCount)
            {
                CompleteCurrentStage("deliver_basket", "将红苹果放进果篮分享给阿狸");
                CurrentStage = FarmTaskStage.AllCompleted;
                PlaySfx(_successClip);
                aliCompanion?.PlayHappyHop();
                OnSystemToast?.Invoke("恭喜小奥！今日农场小任务全部完成，阿狸为你鼓掌！");
            }
            else if (ApplesDelivered < targetAppleCount)
            {
                int need = targetAppleCount - ApplesDelivered;
                OnSystemToast?.Invoke($"已放进果篮 {ApplesDelivered}/{targetAppleCount} 个，再去树下摘 {need} 个吧！");
            }

            OnTaskStateChanged?.Invoke();
            return ApplesDelivered;
        }

        public void RestartAllTasks()
        {
            CurrentStage = FarmTaskStage.GreetAli;
            ApplesInBag = 0;
            ApplesDelivered = 0;
            CurrentStageHelpCount = 0;
            _stageInteractions = 0;
            _stageStartTime = Time.time;

            AppleItem[] apples = FindObjectsByType<AppleItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < apples.Length; i++)
            {
                apples[i].ResetApple();
            }

            fruitBasket?.ResetBasket();
            OnSystemToast?.Invoke("已重新开始农场体验！先按住 V 跟阿狸打个招呼吧～");
            OnTaskStateChanged?.Invoke();
        }

        private void CompleteCurrentStage(string taskCode, string taskName)
        {
            float duration = Mathf.Max(0.5f, Time.time - _stageStartTime);
            RehabDataManager.Instance?.RecordTaskCompletion(
                taskCode, taskName, CurrentStageHelpCount, _stageInteractions, duration);

            CurrentStageHelpCount = 0;
            _stageInteractions = 0;
            _stageStartTime = Time.time;
        }

        private void PlaySfx(AudioClip clip)
        {
            if (sfxAudioSource != null && clip != null)
            {
                sfxAudioSource.PlayOneShot(clip, 0.75f);
            }
        }

        public string GetCurrentTaskShortTitle()
        {
            switch (CurrentStage)
            {
                case FarmTaskStage.GreetAli:
                    return "任务 1/3：按住 V 键跟阿狸打招呼";
                case FarmTaskStage.PickApples:
                    return $"任务 2/3：去果树下按 E 采摘红苹果（{TotalPickedApples}/{targetAppleCount}）";
                case FarmTaskStage.DeliverToBasket:
                    return $"任务 3/3：把红苹果带回阿狸身旁的果篮按 E 放下（已放 {ApplesDelivered}/{targetAppleCount}）";
                default:
                    return "今日农场小任务已全部完成！可以继续跟阿狸自由聊天～";
            }
        }

        /// <summary>
        /// 为 DeepSeek 组装实时场景与空间方位提示，让玩家迷茫时阿狸能精准指路。
        /// </summary>
        public string GetLiveContextForAI()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"当前任务阶段：{GetCurrentTaskShortTitle()}");
            sb.AppendLine($"背包里红苹果数量：{ApplesInBag}，果篮里已放入数量：{ApplesDelivered}，总目标：{targetAppleCount}");
            sb.AppendLine($"玩家小奥本局求助次数：{TotalHelpCount}");

            if (playerTransform != null)
            {
                Vector3 p = playerTransform.position;

                if (aliCompanion != null)
                {
                    sb.AppendLine($"阿狸距离小奥：{DescribeRelativeDirection(p, aliCompanion.transform.position)}");
                }
                if (fruitBasket != null)
                {
                    sb.AppendLine($"果篮距离小奥：{DescribeRelativeDirection(p, fruitBasket.transform.position)}");
                }

                AppleItem nearest = FindNearestUnpickedApple(p);
                if (nearest != null)
                {
                    sb.AppendLine($"最近的一颗未采摘红苹果位置：{DescribeRelativeDirection(p, nearest.transform.position)}");
                }
                else
                {
                    sb.AppendLine("场景中所有红苹果都已经被采摘完毕。");
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// 无密钥离线演示模式下的情境感知回复兜底。
        /// </summary>
        public string GetOfflineContextHint(string userSpeech)
        {
            if (CurrentStage == FarmTaskStage.GreetAli)
            {
                return "你好呀小奥！我是阿狸，很高兴在农场见到你！接下来我们去前面的果树下，按 E 键摘 3 个红苹果吧！";
            }

            if (CurrentStage == FarmTaskStage.PickApples)
            {
                int left = Mathf.Max(0, targetAppleCount - TotalPickedApples);
                string dirText = "前面的果树下";
                if (playerTransform != null)
                {
                    AppleItem nearest = FindNearestUnpickedApple(playerTransform.position);
                    if (nearest != null)
                    {
                        dirText = DescribeRelativeDirection(playerTransform.position, nearest.transform.position);
                    }
                }
                return $"小奥别着急，慢慢来哦！我们还需要再摘 {left} 个红苹果，最近的一颗就在你的{dirText}，走过去按 E 键就行啦！";
            }

            if (CurrentStage == FarmTaskStage.DeliverToBasket)
            {
                string basketDir = (playerTransform != null && fruitBasket != null)
                    ? DescribeRelativeDirection(playerTransform.position, fruitBasket.transform.position)
                    : "我身旁";
                return $"小奥真棒，已经摘够红苹果啦！现在走到我身旁的果篮（在你的{basketDir}），按 E 键放进去就完成任务啦！";
            }

            return "小奥今天表现太棒啦！你已经完成了所有农场小任务，随时可以按住 V 键陪阿狸聊聊天哦！";
        }

        private AppleItem FindNearestUnpickedApple(Vector3 fromPos)
        {
            AppleItem[] apples = FindObjectsByType<AppleItem>(FindObjectsSortMode.None);
            AppleItem best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < apples.Length; i++)
            {
                if (apples[i] == null || apples[i].IsPicked) continue;
                float d = (apples[i].transform.position - fromPos).sqrMagnitude;
                if (d < bestSqr)
                {
                    bestSqr = d;
                    best = apples[i];
                }
            }
            return best;
        }

        private static string DescribeRelativeDirection(Vector3 from, Vector3 to)
        {
            Vector3 diff = to - from;
            diff.y = 0f;
            float dist = diff.magnitude;
            if (dist < 2.2f) return "身旁（很近）";

            string ns = "";
            string ew = "";
            if (diff.z > 1.2f) ns = "前方（北边）";
            else if (diff.z < -1.2f) ns = "后方（南边）";

            if (diff.x > 1.2f) ew = "右边（东边）";
            else if (diff.x < -1.2f) ew = "左边（西边）";

            string dir = string.IsNullOrEmpty(ns) ? ew : (string.IsNullOrEmpty(ew) ? ns : ns + "偏" + ew);
            return $"{dir}约 {Mathf.RoundToInt(dist)} 米处";
        }
    }
}

using System;
using System.Collections.Generic;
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
    /// 农场三项结构化康复任务管理器（支持任意顺序独立实时勾选完成），
    /// 并为 DeepSeek 组装实时任务状态与空间方位上下文。
    /// </summary>
    public class FarmTaskManager : MonoBehaviour
    {
        public static FarmTaskManager Instance { get; private set; }

        public int targetAppleCount = 3;
        public Transform playerTransform;
        public AliCompanion aliCompanion;
        public FruitBasket fruitBasket;
        public AudioSource sfxAudioSource;
        public List<Transform> flutteringButterflies = new List<Transform>();

        private readonly List<Vector3> _butterflyCenters = new List<Vector3>();
        private readonly List<Transform> _butterflyLeftWings = new List<Transform>();
        private readonly List<Transform> _butterflyRightWings = new List<Transform>();

        public bool HasWateringCan { get; private set; }
        public int WateredFlowerCount { get; private set; }
        public int BloomedFlowerCount { get; private set; }

        public bool TaskGreetDone { get; private set; }
        public bool TaskPickDone { get; private set; }
        public bool TaskDeliverDone { get; private set; }
        public int CompletedTaskCount => (TaskGreetDone ? 1 : 0) + (TaskPickDone ? 1 : 0) + (TaskDeliverDone ? 1 : 0);
        public bool AllTasksCompleted => TaskGreetDone && TaskPickDone && TaskDeliverDone;

        public FarmTaskStage CurrentStage
        {
            get
            {
                if (AllTasksCompleted) return FarmTaskStage.AllCompleted;
                if (!TaskGreetDone) return FarmTaskStage.GreetAli;
                if (!TaskPickDone) return FarmTaskStage.PickApples;
                return FarmTaskStage.DeliverToBasket;
            }
        }

        public int ApplesInBag { get; private set; }
        public int ApplesDelivered { get; private set; }
        public int TotalPickedApples => ApplesInBag + ApplesDelivered;
        public int CurrentStageHelpCount { get; private set; }
        public int TotalHelpCount { get; private set; }

        public event Action OnTaskStateChanged;
        public event Action<string> OnSystemToast;

        private float _sessionStartTime;
        private float _lastMilestoneTime;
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
            _sessionStartTime = Time.time;
            _lastMilestoneTime = Time.time;
            _pickClip = WavUtility.CreateChimeClip(660f, 880f, 0.16f);
            _successClip = WavUtility.CreateChimeClip(523.25f, 1046.5f, 0.35f);
        }

        private void Start()
        {
            _butterflyCenters.Clear();
            _butterflyLeftWings.Clear();
            _butterflyRightWings.Clear();

            for (int i = 0; i < flutteringButterflies.Count; i++)
            {
                Transform bf = flutteringButterflies[i];
                _butterflyCenters.Add(bf != null ? bf.position : Vector3.zero);
                ResolveButterflyWingPivots(bf, out Transform leftWing, out Transform rightWing);
                _butterflyLeftWings.Add(leftWing);
                _butterflyRightWings.Add(rightWing);
            }
            OnTaskStateChanged?.Invoke();
        }

        /// <summary>
        /// 绑定蝴蝶左右翅膀枢轴（优先读取 FarmSceneBuilder 预建的 LeftWingPivot / RightWingPivot；
        /// 若旧场景未预建，则在运行时自动按左右 X 坐标为双翼创建铰链枢轴）。
        /// </summary>
        private static void ResolveButterflyWingPivots(Transform bf, out Transform leftWing, out Transform rightWing)
        {
            leftWing = null;
            rightWing = null;
            if (bf == null) return;

            leftWing = bf.Find("LeftWingPivot");
            rightWing = bf.Find("RightWingPivot");
            if (leftWing != null || rightWing != null) return;

            MeshRenderer[] renderers = bf.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length < 2) return;

            Bounds totalBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                totalBounds.Encapsulate(renderers[i].bounds);
            }

            float minSpan = Mathf.Max(totalBounds.size.x, totalBounds.size.z) * 0.06f;
            float bodyLocalY = bf.InverseTransformPoint(totalBounds.center).y;

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                Vector3 localCenter = bf.InverseTransformPoint(mr.bounds.center);
                if (Mathf.Abs(localCenter.x) <= minSpan) continue;

                Vector3 localMin = bf.InverseTransformPoint(mr.bounds.min);
                Vector3 localMax = bf.InverseTransformPoint(mr.bounds.max);
                bool isLeft = localCenter.x < 0f;
                float hingeX = isLeft ? Mathf.Min(0f, Mathf.Max(localMin.x, localMax.x)) : Mathf.Max(0f, Mathf.Min(localMin.x, localMax.x));

                GameObject pivotObj = new GameObject(isLeft ? "LeftWingPivot" : "RightWingPivot");
                pivotObj.transform.SetParent(bf, false);
                pivotObj.transform.localPosition = new Vector3(hingeX, bodyLocalY, localCenter.z);
                pivotObj.transform.localRotation = Quaternion.identity;
                pivotObj.transform.localScale = Vector3.one;

                mr.transform.SetParent(pivotObj.transform, true);
                if (isLeft && leftWing == null) leftWing = pivotObj.transform;
                else if (!isLeft && rightWing == null) rightWing = pivotObj.transform;
            }
        }

        private void Update()
        {
            for (int i = 0; i < flutteringButterflies.Count && i < _butterflyCenters.Count; i++)
            {
                Transform bf = flutteringButterflies[i];
                if (bf == null) continue;

                // 1. 扇动翅膀动画（左右翼围绕躯干中轴 +Z 对称上下扇动）
                float flapFreq = 12.5f + (i % 3) * 1.5f;
                float flapWave = Mathf.Sin(Time.time * flapFreq + i * 2.1f);
                float flapDeg = flapWave * 38f - 4f; // 上扬 +34° / 下扑 -42°

                Transform lw = i < _butterflyLeftWings.Count ? _butterflyLeftWings[i] : null;
                Transform rw = i < _butterflyRightWings.Count ? _butterflyRightWings[i] : null;
                if (lw != null) lw.localRotation = Quaternion.Euler(0f, 0f, -flapDeg);
                if (rw != null) rw.localRotation = Quaternion.Euler(0f, 0f, flapDeg);

                // 2. 轻柔 8 字形花间盘旋 + 随下扑轻微抬升
                float speed = 0.68f + i * 0.10f;
                float t = Time.time * speed + i * 1.6f;
                float rx = 1.45f + (i % 2) * 0.45f;
                float rz = 0.72f + (i % 2) * 0.25f;
                float liftPulse = -flapWave * 0.035f;

                Vector3 nextPos = _butterflyCenters[i] + new Vector3(
                    Mathf.Sin(t) * rx,
                    Mathf.Sin(t * 2.1f) * 0.22f + liftPulse,
                    Mathf.Sin(t * 2f) * rz);

                Vector3 delta = nextPos - bf.position;
                Vector3 horiz = new Vector3(delta.x, 0f, delta.z);
                bf.position = nextPos;
                if (horiz.sqrMagnitude > 0.00001f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(horiz.normalized, Vector3.up);
                    float pitchTilt = Mathf.Clamp(-delta.y * 28f, -12f, 12f);
                    bf.rotation = Quaternion.Slerp(bf.rotation, lookRot * Quaternion.Euler(pitchTilt, 0f, 0f), Time.deltaTime * 5f);
                }
            }
        }

        public void NotifyPlayerAskedHelp()
        {
            CurrentStageHelpCount++;
            TotalHelpCount++;
            OnTaskStateChanged?.Invoke();
        }

        public void NotifyBonusInteraction(string toastMessage)
        {
            _stageInteractions++;
            if (!string.IsNullOrEmpty(toastMessage))
            {
                OnSystemToast?.Invoke(toastMessage);
            }
        }

        public void SetWateringCanPicked(bool picked)
        {
            HasWateringCan = picked;
        }

        public void NotifyFlowerWatered(bool fullyBloomed, string toastMessage)
        {
            WateredFlowerCount++;
            if (fullyBloomed)
            {
                BloomedFlowerCount++;
            }
            _stageInteractions++;
            if (!string.IsNullOrEmpty(toastMessage))
            {
                OnSystemToast?.Invoke(toastMessage);
            }
            if (fullyBloomed)
            {
                OnTaskStateChanged?.Invoke();
            }
        }

        public void NotifyGreetedAli()
        {
            if (TaskGreetDone) return;

            TaskGreetDone = true;
            _stageInteractions++;
            RecordCompletedTask("greet_ali", "向小伙伴阿狸打招呼");
            PlaySfx(_successClip);
            aliCompanion?.PlayHappyHop();

            if (AllTasksCompleted)
            {
                OnSystemToast?.Invoke("太棒了小奥！今日三项农场任务已全部完成，阿狸为你鼓掌！");
            }
            else if (!TaskPickDone)
            {
                OnSystemToast?.Invoke("任务 1 已完成！接下来去果树下采摘 3 个红苹果吧～");
            }
            else if (!TaskDeliverDone)
            {
                OnSystemToast?.Invoke("任务 1 已完成！快把背包里的红苹果放进阿狸身旁的果篮吧～");
            }

            OnTaskStateChanged?.Invoke();
        }

        public void NotifyApplePicked()
        {
            ApplesInBag++;
            _stageInteractions++;
            PlaySfx(_pickClip);

            if (!TaskPickDone && TotalPickedApples >= targetAppleCount)
            {
                TaskPickDone = true;
                RecordCompletedTask("pick_apples", $"采摘 {targetAppleCount} 个成熟红苹果");
                PlaySfx(_successClip);
                aliCompanion?.PlayHappyHop();

                if (AllTasksCompleted)
                {
                    OnSystemToast?.Invoke("恭喜小奥！今日三项农场小任务全部完成！");
                }
                else
                {
                    OnSystemToast?.Invoke("任务 2 已完成！红苹果摘够啦，快去放到阿狸身旁的果篮里吧！");
                }
            }
            else if (!TaskPickDone)
            {
                OnSystemToast?.Invoke($"采摘成功！红苹果进度：{TotalPickedApples}/{targetAppleCount}");
            }
            else
            {
                OnSystemToast?.Invoke($"又多摘了 1 个红苹果！（背包共 {ApplesInBag} 个）");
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

            if (!TaskDeliverDone && ApplesDelivered >= targetAppleCount)
            {
                TaskDeliverDone = true;
                RecordCompletedTask("deliver_basket", "将红苹果放进果篮分享给阿狸");
                PlaySfx(_successClip);
                aliCompanion?.PlayHappyHop();

                if (AllTasksCompleted)
                {
                    OnSystemToast?.Invoke("恭喜小奥！今日三项农场小任务全部完成，阿狸为你鼓掌！");
                }
                else if (!TaskGreetDone)
                {
                    OnSystemToast?.Invoke("任务 3 已完成！最后按住 V 键跟阿狸打个招呼就大功告成啦～");
                }
                else
                {
                    OnSystemToast?.Invoke("任务 3 已完成！果篮装满红苹果啦！");
                }
            }
            else if (!TaskDeliverDone)
            {
                int need = Mathf.Max(0, targetAppleCount - ApplesDelivered);
                OnSystemToast?.Invoke($"已放进果篮 {ApplesDelivered}/{targetAppleCount} 个，再去树下摘 {need} 个吧！");
            }
            else
            {
                OnSystemToast?.Invoke($"果篮里现在共有 {ApplesDelivered} 个红苹果，好丰盛呀！");
            }

            OnTaskStateChanged?.Invoke();
            return ApplesDelivered;
        }

        public void RestartAllTasks()
        {
            TaskGreetDone = false;
            TaskPickDone = false;
            TaskDeliverDone = false;
            ApplesInBag = 0;
            ApplesDelivered = 0;
            HasWateringCan = false;
            WateredFlowerCount = 0;
            BloomedFlowerCount = 0;
            CurrentStageHelpCount = 0;
            _stageInteractions = 0;
            _sessionStartTime = Time.time;
            _lastMilestoneTime = Time.time;

            AppleItem[] apples = FindObjectsByType<AppleItem>(FindObjectsInactive.Include);
            for (int i = 0; i < apples.Length; i++)
            {
                apples[i].ResetApple();
            }

            FarmInteractable[] props = FindObjectsByType<FarmInteractable>(FindObjectsInactive.Include);
            for (int i = 0; i < props.Length; i++)
            {
                if (props[i] != null && props[i].propMode == FarmPropMode.GrowableFlower)
                {
                    props[i].ResetFlower();
                }
            }

            fruitBasket?.ResetBasket();
            OnSystemToast?.Invoke("已重新开始农场体验！可以按住 V 跟阿狸打招呼，或去果树下摘红苹果～");
            OnTaskStateChanged?.Invoke();
        }

        private void RecordCompletedTask(string taskCode, string taskName)
        {
            float duration = Mathf.Max(0.5f, Time.time - _lastMilestoneTime);
            RehabDataManager.Instance?.RecordTaskCompletion(
                taskCode, taskName, CurrentStageHelpCount, _stageInteractions, duration);

            CurrentStageHelpCount = 0;
            _stageInteractions = 0;
            _lastMilestoneTime = Time.time;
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
            if (AllTasksCompleted)
            {
                return "今日农场三项小任务已全部完成！可以继续跟阿狸自由聊天～";
            }
            if (!TaskGreetDone)
            {
                return "任务 1：按住 V 键向阿狸打招呼";
            }
            if (!TaskPickDone)
            {
                return $"任务 2：去果树下按 E 采摘红苹果（{Mathf.Min(TotalPickedApples, targetAppleCount)}/{targetAppleCount}）";
            }
            return $"任务 3：把红苹果放进阿狸身旁的果篮（{Mathf.Min(ApplesDelivered, targetAppleCount)}/{targetAppleCount}）";
        }

        public string GetLiveContextForAI()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"总任务完成进度：{CompletedTaskCount}/3");
            sb.AppendLine($"- 任务1（向阿狸打招呼）：{(TaskGreetDone ? "已完成" : "未完成")}");
            sb.AppendLine($"- 任务2（采摘{targetAppleCount}个红苹果）：{(TaskPickDone ? "已完成" : $"进行中，已采 {TotalPickedApples}/{targetAppleCount}")}");
            sb.AppendLine($"- 任务3（把红苹果放进果篮）：{(TaskDeliverDone ? "已完成" : $"进行中，已放入 {ApplesDelivered}/{targetAppleCount}")}");
            sb.AppendLine($"当前建议下一步：{GetCurrentTaskShortTitle()}");
            sb.AppendLine($"背包里红苹果数量：{ApplesInBag}，果篮里已放入数量：{ApplesDelivered}");
            if (WateredFlowerCount > 0 || BloomedFlowerCount > 0)
            {
                sb.AppendLine($"趣味浇花互动：已浇花 {WateredFlowerCount} 次，已完全绽放 {BloomedFlowerCount} 朵小花");
            }
            sb.AppendLine($"本局累计求助次数：{TotalHelpCount}，已体验时长：{Mathf.RoundToInt(Time.time - _sessionStartTime)} 秒");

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

        public string GetOfflineContextHint(string userSpeech)
        {
            if (AllTasksCompleted)
            {
                return "小奥今天表现太棒啦！三项农场小任务都完成了，随时可以按住 V 键陪阿狸聊天哦！";
            }

            if (!TaskPickDone)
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

            if (!TaskDeliverDone)
            {
                string basketDir = (playerTransform != null && fruitBasket != null)
                    ? DescribeRelativeDirection(playerTransform.position, fruitBasket.transform.position)
                    : "我身旁";
                return $"小奥真棒，红苹果已经摘够啦！现在走到我身旁的果篮（在你的{basketDir}），按 E 键放进去吧！";
            }

            return "你好呀小奥！你刚才把红苹果都整理得真整齐，阿狸为你点赞！";
        }

        private AppleItem FindNearestUnpickedApple(Vector3 fromPos)
        {
            AppleItem[] apples = FindObjectsByType<AppleItem>();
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
